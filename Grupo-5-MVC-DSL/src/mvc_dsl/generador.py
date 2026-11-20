"""Materializa una aplicación MVC autónoma a partir de una IR validada."""

from __future__ import annotations

import hashlib
import json
import os
from contextlib import suppress
from functools import partial
from importlib.resources import files
from pathlib import Path, PurePosixPath
from tempfile import TemporaryDirectory
from time import sleep

from jinja2 import Environment, StrictUndefined, TemplateError

from .ir import ProyectoIR


class ErrorGeneracion(Exception):
    """Fallo de infraestructura, independiente de los diagnósticos del DSL."""


VERSION_PLANTILLAS = 1

COMUNES = (
    ".env.example",
    ".gitignore",
    "README.md",
    "requirements.txt",
    "alembic.ini",
    "migrations/env.py",
    "migrations/versions/0001_inicial.py",
    "app_mvc/__init__.py",
    "app_mvc/db.py",
    "app_mvc/seguridad.py",
    "app_mvc/crud.py",
    "app_mvc/validadores.py",
    "app_mvc/modelos/__init__.py",
    "app_mvc/modelos/_usuario.py",
    "app_mvc/controladores/__init__.py",
    "app_mvc/formularios/__init__.py",
    "app_mvc/templates/base.html",
    "app_mvc/templates/inicio.html",
    "app_mvc/templates/login.html",
    "app_mvc/templates/error.html",
    "app_mvc/templates/formulario.html",
    "app_mvc/static/estilos.css",
)

POR_ENTIDAD = {
    "entidad/modelo.py": "app_mvc/modelos/{slug}.py",
    "entidad/controlador.py": "app_mvc/controladores/{slug}.py",
    "entidad/formulario.py": "app_mvc/formularios/{slug}.py",
    "entidad/index.html": "app_mvc/templates/{slug}/index.html",
    "entidad/detail.html": "app_mvc/templates/{slug}/detail.html",
    "entidad/create.html": "app_mvc/templates/{slug}/create.html",
    "entidad/edit.html": "app_mvc/templates/{slug}/edit.html",
    "entidad/delete.html": "app_mvc/templates/{slug}/delete.html",
}

TIPOS_SA = {
    "ENTERO": "Integer",
    "TEXTO": "Unicode",
    "DECIMAL": "Numeric",
    "BOOLEANO": "Boolean",
    # DATE también conserva el tipo cuando Alembic no conecta al servidor.
    "FECHA": "DATE",
}
TIPOS_PY = {
    "ENTERO": "int",
    "TEXTO": "str",
    "DECIMAL": "_decimal.Decimal",
    "BOOLEANO": "bool",
    "FECHA": "_datetime.date",
}
RESTRICCIONES_FIJAS = {"alembic_version_pkc", "ck_mvc_usuario_rol", "uq_mvc_usuario_nombre"}


def _tipo_sql(campo, alias="sa"):
    argumentos = ", ".join(map(str, campo.tipo.argumentos))
    return f"{alias}.{TIPOS_SA[campo.tipo.nombre]}({argumentos})"


def _nombre_restriccion(prefijo, entidad, campo, nombres_ocupados):
    nombre = f"{prefijo}_{entidad.tabla}_{campo.nombre}"
    # Las restricciones de SQL Server comparten el espacio de nombres del esquema.
    # Dos guiones bajos separan la tabla del campo cuando la unión simple es ambigua.
    if "_" in entidad.tabla or nombre in nombres_ocupados:
        nombre = f"{prefijo}_{entidad.tabla}__{campo.nombre}"
    if len(nombre) > 128:
        huella = _sha(nombre.encode("ascii"))[:12]
        return f"{nombre[:115]}_{huella}"
    return nombre


def _sha(contenido: bytes) -> str:
    return hashlib.sha256(contenido).hexdigest()


def _json(objeto) -> bytes:
    return (json.dumps(objeto, ensure_ascii=False, indent=2, sort_keys=True) + "\n").encode("utf-8")


def _plan(proyecto):
    for ruta in COMUNES:
        yield ruta, ruta, None
    for entidad in proyecto.entidades:
        for plantilla, patron in POR_ENTIDAD.items():
            yield plantilla, patron.format(slug=entidad.slug), entidad


def _validar_ruta(ruta, usadas):
    relativa = PurePosixPath(ruta)
    normalizada = ruta.casefold()
    if (
        relativa.is_absolute()
        or relativa.as_posix() != ruta
        or any(p in {"..", "."} or any(c in p for c in ':\\*?<>|"') for p in relativa.parts)
        or normalizada in usadas
    ):
        raise ErrorGeneracion("El plan contiene una ruta de artefacto inválida o duplicada.")
    usadas.add(normalizada)
    return relativa


def _renderizar(proyecto):
    # Delimitadores propios para conservar intacto el Jinja de las vistas Flask.
    entorno = Environment(
        variable_start_string="<<|",
        variable_end_string="|>>",
        block_start_string="[%",
        block_end_string="%]",
        undefined=StrictUndefined,
        trim_blocks=True,
        lstrip_blocks=True,
        keep_trailing_newline=True,
    )
    recursos = files("mvc_dsl").joinpath("plantillas")
    entidades = {entidad.nombre: entidad for entidad in proyecto.entidades}
    tablas = tuple(entidades[nombre] for nombre in proyecto.orden_creacion)
    nombres_ocupados = RESTRICCIONES_FIJAS | {entidad.tabla for entidad in tablas}
    restriccion = partial(_nombre_restriccion, nombres_ocupados=nombres_ocupados)
    salidas = []
    usadas = {"manifiesto.json"}
    for plantilla, ruta, entidad in _plan(proyecto):
        relativa = _validar_ruta(ruta, usadas)
        fuente = recursos.joinpath(*PurePosixPath(plantilla + ".jinja").parts).read_text(encoding="utf-8")
        contenido = entorno.from_string(fuente).render(
            proyecto=proyecto,
            entidad=entidad,
            tablas=tablas,
            tipos_py=TIPOS_PY,
            tipo_sql=_tipo_sql,
            restriccion=restriccion,
        )
        if relativa.suffix == ".py":
            compile(contenido, ruta, "exec", dont_inherit=True)
        salidas.append((relativa, contenido.encode("utf-8")))
    return salidas


def _publicar(staging, destino):
    # Windows puede impedir el primer renombrado mientras inspecciona los archivos nuevos.
    for espera in (0.05, 0.10, 0.20, 0.40, None):
        if os.path.lexists(destino):
            raise ErrorGeneracion("El destino ya existe. Elija una carpeta nueva.")
        try:
            staging.rename(destino)
        except OSError as error:
            if espera is None or getattr(error, "winerror", None) not in {5, 32}:
                raise
            sleep(espera)
        else:
            return


def generar(proyecto: ProyectoIR, fuente_normalizada: str, destino: Path) -> dict:
    """Publica toda la salida en un destino nuevo y devuelve su manifiesto."""
    destino = Path(destino).absolute()
    padre = destino.parent
    llave = _sha(destino.name.casefold().encode("utf-8"))[:24]
    bloqueo = padre / f".mvcdsl-{llave}.lock"
    try:
        padre.mkdir(parents=True, exist_ok=True)
        try:
            fd = os.open(bloqueo, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
        except FileExistsError:
            raise ErrorGeneracion("Ya hay una publicación en curso para ese destino.") from None
        os.close(fd)
        try:
            if os.path.lexists(destino):
                raise ErrorGeneracion("El destino ya existe. Elija una carpeta nueva.")
            salidas = _renderizar(proyecto)
            manifiesto = {
                "version": VERSION_PLANTILLAS,
                "proyecto": proyecto.nombre,
                "fuente_sha256": _sha(fuente_normalizada.encode("utf-8")),
                "ir_sha256": _sha(_json(proyecto.a_dict())),
                "archivos": [
                    {"ruta": ruta.as_posix(), "tamano": len(contenido), "sha256": _sha(contenido)}
                    for ruta, contenido in sorted(salidas)
                ],
            }
            salidas.append((PurePosixPath("manifiesto.json"), _json(manifiesto)))
            with TemporaryDirectory(prefix=".mvcdsl-", dir=padre, ignore_cleanup_errors=True) as temporal:
                staging = Path(temporal)
                for ruta, contenido in salidas:
                    archivo = staging.joinpath(*ruta.parts)
                    archivo.parent.mkdir(parents=True, exist_ok=True)
                    archivo.write_bytes(contenido)
                _publicar(staging, destino)
            return manifiesto
        finally:
            with suppress(OSError):
                bloqueo.unlink(missing_ok=True)
    except (OSError, TemplateError, SyntaxError, ValueError) as error:
        raise ErrorGeneracion(f"No se pudo publicar la aplicación ({type(error).__name__}).") from error
