import hashlib
import json
import re
import shutil
from pathlib import Path, PurePosixPath
from uuid import uuid4

import sqlalchemy as sa
from flask import current_app
from sqlalchemy.exc import SQLAlchemyError
from sqlalchemy.orm import Session

from .modelos import Artefacto, Compilacion, Diagnostico, FuenteVersion, Proyecto, ahora


class ConflictoProyecto(Exception):
    pass


def nueva_fuente(proyecto_id: int, numero: int, texto: str) -> FuenteVersion:
    normalizado = texto.replace("\r\n", "\n").replace("\r", "\n")
    return FuenteVersion(proyecto_id=proyecto_id, numero=numero, texto=normalizado,
                         sha256=hashlib.sha256(normalizado.encode("utf-8")).hexdigest())


def crear_proyecto(db: Session, nombre: str, texto: str) -> int:
    proyecto = Proyecto(nombre=nombre)
    db.add(proyecto)
    db.flush()
    proyecto_id = proyecto.id
    db.add(nueva_fuente(proyecto_id, 1, texto))
    db.commit()
    return proyecto_id


def editar_proyecto(db: Session, proyecto_id: int, version: int, nombre: str, texto: str) -> None:
    cambio = db.execute(sa.update(Proyecto).where(Proyecto.id == proyecto_id, Proyecto.version_actual == version)
                       .values(nombre=nombre, version_actual=version + 1, actualizado=ahora())
                       .execution_options(synchronize_session=False))
    if cambio.rowcount != 1:
        db.rollback()
        raise ConflictoProyecto("La definición cambió. Vuelve al detalle y abre el formulario actualizado.")
    db.add(nueva_fuente(proyecto_id, version + 1, texto))
    db.commit()


def eliminar_borrador(db: Session, proyecto_id: int) -> None:
    # La escritura reclama el borrador antes de tocar sus versiones. La creación de una
    # compilación toma el mismo bloqueo de escritura sobre el proyecto.
    borrador = db.execute(sa.update(Proyecto).where(Proyecto.id == proyecto_id, Proyecto.estado == "borrador")
                          .values(estado="borrador").execution_options(synchronize_session=False))
    if borrador.rowcount != 1:
        db.rollback()
        raise ConflictoProyecto("La definición tiene historial de compilación y se conserva.")
    db.execute(sa.delete(FuenteVersion).where(FuenteVersion.proyecto_id == proyecto_id)
               .execution_options(synchronize_session=False))
    db.execute(sa.delete(Proyecto).where(Proyecto.id == proyecto_id).execution_options(synchronize_session=False))
    db.commit()


def carpeta_compilacion(clave: str) -> Path:
    if not re.fullmatch(r"[a-f0-9]{32}", clave):
        raise ValueError("Identificador de carpeta inválido.")
    raiz = Path(current_app.config["ARTIFACT_ROOT"]).resolve()
    carpeta = raiz / clave
    if carpeta.resolve() != carpeta:
        raise ValueError("La carpeta de compilación redirige a otra ubicación.")
    return carpeta


def leer_artefacto(carpeta: Path, ruta: str, tamano: int | None = None) -> bytes:
    relativa = PurePosixPath(ruta)
    if (relativa.is_absolute() or not relativa.parts or ".." in relativa.parts
            or "\\" in ruta or ":" in ruta or relativa.as_posix() != ruta):
        raise ValueError("Ruta de artefacto inválida.")
    archivo = carpeta.joinpath(*relativa.parts).resolve()
    if not archivo.is_relative_to(carpeta) or not archivo.is_file():
        raise ValueError("Artefacto fuera de su compilación o ausente.")
    with archivo.open("rb") as stream:
        if tamano is None:
            return stream.read()
        datos = stream.read(tamano + 1)
    if len(datos) != tamano:
        raise ValueError("Tamaño de artefacto incoherente.")
    return datos


def _registrar_artefactos(db: Session, compilacion_id: int, carpeta: Path, manifiesto: dict) -> None:
    for archivo in manifiesto["archivos"]:
        ruta, tamano, sha = archivo["ruta"], archivo["tamano"], archivo["sha256"]
        datos = leer_artefacto(carpeta, ruta, tamano)
        if hashlib.sha256(datos).hexdigest() != sha:
            raise ValueError("Huella de artefacto incoherente.")
        db.add(Artefacto(compilacion_id=compilacion_id, ruta=ruta, tamano=tamano, sha256=sha))
    datos = leer_artefacto(carpeta, "manifiesto.json")
    db.add(Artefacto(compilacion_id=compilacion_id, ruta="manifiesto.json", tamano=len(datos),
                     sha256=hashlib.sha256(datos).hexdigest()))


def _guardar_error(db: Session, compilacion_id: int, fase: str, codigo: str, mensaje: str,
                  inspeccion: str | None, carpeta_publicada: Path | None) -> None:
    db.rollback()
    compilacion = db.get(Compilacion, compilacion_id)
    # Si se perdió la conexión al confirmar, primero comprobamos el estado persistido.
    if compilacion is None or compilacion.estado == "exito":
        return
    compilacion.estado = "error"
    compilacion.fase = fase
    compilacion.finalizada = ahora()
    compilacion.inspeccion_json = inspeccion
    db.add(Diagnostico(compilacion_id=compilacion_id, fase=fase, codigo=codigo, mensaje=mensaje))
    db.commit()
    if carpeta_publicada is not None:
        try:
            shutil.rmtree(carpeta_publicada)
        except OSError as error:
            current_app.logger.warning("Limpieza de compilación %s: %s", compilacion_id, type(error).__name__)


def compilar_fuente(db: Session, fuente: FuenteVersion) -> int:
    from mvc_dsl import analizar
    from mvc_dsl.generador import ErrorGeneracion, generar

    texto, fuente_id, numero = fuente.texto, fuente.id, fuente.numero
    marcado = db.execute(sa.update(Proyecto).where(Proyecto.id == fuente.proyecto_id)
                         .values(estado="con_historial").execution_options(synchronize_session=False))
    if marcado.rowcount != 1:
        db.rollback()
        raise ConflictoProyecto("La definición ya no está disponible.")
    compilacion = Compilacion(fuente_id=fuente_id, carpeta=uuid4().hex)
    db.add(compilacion)
    db.flush()
    compilacion_id, clave = compilacion.id, compilacion.carpeta
    db.commit()

    inspeccion, carpeta_publicada = None, None
    try:
        resultado = analizar(texto, f"fuente-{fuente_id}-v{numero}.mvcdsl")
        inspeccion = json.dumps(resultado.a_dict(), ensure_ascii=False, indent=2)
        if resultado.correcto:
            destino = carpeta_compilacion(clave)
            manifiesto = generar(resultado.ir, resultado.fuente, destino)
            carpeta_publicada = destino
            _registrar_artefactos(db, compilacion_id, destino, manifiesto)
            compilacion.estado, compilacion.fase = "exito", "generacion"
        else:
            for diagnostico in resultado.diagnosticos:
                db.add(Diagnostico(compilacion_id=compilacion_id, fase=diagnostico.fase, codigo=diagnostico.codigo,
                                   mensaje=diagnostico.mensaje, linea=diagnostico.linea, columna=diagnostico.columna))
            compilacion.estado, compilacion.fase = "error", resultado.diagnosticos[0].fase
        compilacion.inspeccion_json = inspeccion
        compilacion.finalizada = ahora()
        db.commit()
    except (ErrorGeneracion, OSError, SQLAlchemyError, ValueError) as error:
        current_app.logger.error("Compilación %s: %s", compilacion_id, type(error).__name__)
        es_bd = isinstance(error, SQLAlchemyError)
        codigo = "INF_REGISTRO" if es_bd else "INF_GENERACION"
        mensaje = ("No fue posible registrar el resultado de compilación." if es_bd
                   else "No fue posible publicar los archivos generados.")
        _guardar_error(db, compilacion_id, "infraestructura", codigo, mensaje, inspeccion, carpeta_publicada)
    return compilacion_id
