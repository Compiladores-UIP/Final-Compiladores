"""Registro de símbolos y resolución de tipos, claves y dependencias."""

import keyword
import re
from collections import deque
from dataclasses import asdict, dataclass

from .ast_nodes import CampoDecl, EntidadDecl, ModificadorDecl, ProyectoDecl, RelacionDecl, TipoDecl
from .diagnosticos import Diagnostico, Span
from .ir import CampoIR, ClaveForaneaIR, EntidadIR, ProyectoIR, RelacionIR, TipoIR


SNAKE_CASE = re.compile(r"[a-z][a-z0-9]*(?:_[a-z0-9]+)*")
NOMBRE_ENTIDAD = re.compile(r"[A-Z][A-Za-z0-9]*")
DISPOSITIVO_WINDOWS = re.compile(r"(?:con|prn|aux|nul|com[1-9]|lpt[1-9])")
NOMBRES_SISTEMA = {
    "alembic", "alembic_version", "alembic_version_pkc", "app_mvc", "auth", "base",
    "ck_mvc_usuario_rol", "config", "configuracion",
    "controladores", "db", "error", "errors", "errores", "extensions", "extensiones",
    "formularios", "forms", "index", "information_schema", "login", "logout", "migrations",
    "models", "modelos", "mvc_usuario", "runtime", "seguridad", "static", "sys", "templates",
    "uq_mvc_usuario_nombre", "usuario",
}
CAMPOS_RESERVADOS = {
    "csrf_token", "data", "dispatch", "errors", "form_errors", "hidden_tag", "is_submitted",
    "meta", "metadata", "populate_obj", "process", "query", "query_class", "registry",
    "submit", "validate", "validate_on_submit",
}
SQL_SIN_ARGUMENTOS = {"ENTERO": "INT", "BOOLEANO": "BIT", "FECHA": "DATE"}


@dataclass(frozen=True, slots=True)
class SimboloCampo:
    nombre: str
    tipo: str
    span: Span


@dataclass(frozen=True, slots=True)
class SimboloEntidad:
    nombre: str
    slug: str
    span: Span
    campos: tuple[SimboloCampo, ...]

    def a_dict(self) -> dict:
        return {
            "nombre": self.nombre, "slug": self.slug, "span": asdict(self.span),
            "campos": [asdict(campo) for campo in self.campos],
        }


@dataclass(frozen=True, slots=True)
class TablaSimbolos:
    entidades: tuple[SimboloEntidad, ...]

    def a_dict(self) -> dict:
        return {"entidades": [entidad.a_dict() for entidad in self.entidades]}


@dataclass(frozen=True, slots=True)
class ResultadoSemantico:
    simbolos: TablaSimbolos
    ir: ProyectoIR | None
    diagnosticos: tuple[Diagnostico, ...]


def normalizar_nombre(nombre: str) -> str:
    limite_palabra = r"(?<=[A-Z])(?=[A-Z][a-z])|(?<=[a-z0-9])(?=[A-Z])"
    return re.sub(limite_palabra, "_", nombre).lower()


def _argumento_numerico(lexema: str) -> int:
    # Ningún argumento válido tiene más de cuatro dígitos significativos.
    digitos = lexema.lstrip("0") or "0"
    return int(digitos) if len(digitos) <= 4 else 10000


class AnalizadorSemantico:
    def __init__(self, ast: ProyectoDecl):
        self.ast = ast
        self.entidades: dict[str, EntidadDecl] = {}
        self.campos: dict[str, dict[str, CampoDecl]] = {}
        self.slugs: dict[str, str] = {}
        self.tipos: dict[tuple[str, str], TipoIR] = {}
        self.modificadores: dict[tuple[str, str], dict[str, ModificadorDecl]] = {}
        self.pk_validas: set[str] = set()
        self.fks: dict[tuple[str, str], ClaveForaneaIR] = {}
        self.diagnosticos: list[Diagnostico] = []

    def error(self, codigo: str, mensaje: str, span: Span) -> None:
        self.diagnosticos.append(Diagnostico("semantica", codigo, mensaje, span))

    def validar_nombre(self, nombre: str, span: Span, clase: str) -> None:
        es_entidad = clase == "entidad"
        patron = NOMBRE_ENTIDAD if es_entidad else SNAKE_CASE
        if len(nombre) > 48 or not patron.fullmatch(nombre):
            formato = "inicial mayúscula y solo letras ASCII o dígitos" if es_entidad else "snake_case ASCII"
            self.error("SEM_NOMBRE", f"El nombre de {clase} {nombre!r} requiere {formato} y hasta 48 caracteres.", span)
            return

        normalizado = normalizar_nombre(nombre)
        if (
            keyword.iskeyword(nombre) or keyword.issoftkeyword(nombre)
            or keyword.iskeyword(normalizado) or keyword.issoftkeyword(normalizado)
            or (clase == "campo" and normalizado in CAMPOS_RESERVADOS)
            or (clase != "campo" and normalizado in NOMBRES_SISTEMA)
            or (clase != "campo" and DISPOSITIVO_WINDOWS.fullmatch(normalizado))
        ):
            self.error("SEM_NOMBRE", f"El nombre de {clase} {nombre!r} está reservado.", span)

    def registrar_simbolos(self) -> TablaSimbolos:
        self.validar_nombre(self.ast.nombre, self.ast.span_nombre, "proyecto")
        slugs: dict[str, str] = {}
        simbolos: list[SimboloEntidad] = []
        for entidad in self.ast.entidades:
            nombre = entidad.nombre
            self.validar_nombre(nombre, entidad.span_nombre, "entidad")
            if nombre in self.entidades:
                self.error("SEM_DUPLICADO", f"La entidad {nombre!r} ya existe.", entidad.span_nombre)
                continue
            slug = normalizar_nombre(nombre)
            if slug in slugs:
                self.error(
                    "SEM_DUPLICADO",
                    f"{nombre!r} y {slugs[slug]!r} coinciden en la ruta y tabla {slug!r}.",
                    entidad.span_nombre,
                )
            slugs.setdefault(slug, nombre)
            self.slugs[nombre] = slug
            self.entidades[nombre] = entidad

            campos: dict[str, CampoDecl] = {}
            campos_por_nombre_sql: dict[str, CampoDecl] = {}
            for campo in entidad.campos:
                self.validar_nombre(campo.nombre, campo.span_nombre, "campo")
                nombre_sql = campo.nombre.lower()
                if nombre_sql in campos_por_nombre_sql:
                    self.error(
                        "SEM_DUPLICADO", f"El campo {nombre}.{campo.nombre} coincide con "
                        f"{campos_por_nombre_sql[nombre_sql].nombre!r}.", campo.span_nombre,
                    )
                else:
                    campos_por_nombre_sql[nombre_sql] = campo
                campos.setdefault(campo.nombre, campo)
            self.campos[nombre] = campos
            simbolos.append(SimboloEntidad(
                nombre, slug, entidad.span_nombre,
                tuple(SimboloCampo(c.nombre, c.tipo.nombre, c.span_nombre) for c in campos.values()),
            ))

        if not self.entidades:
            self.error("SEM_ENTIDAD", "El proyecto debe declarar al menos una entidad.", self.ast.span_nombre)
        return TablaSimbolos(tuple(simbolos))

    def resolver_tipo(self, tipo: TipoDecl) -> TipoIR | None:
        nombre = tipo.nombre
        args = tuple(_argumento_numerico(lexema) for lexema in tipo.argumentos)
        if nombre in SQL_SIN_ARGUMENTOS:
            if not args:
                return TipoIR(nombre, args, SQL_SIN_ARGUMENTOS[nombre])
            mensaje = f"{nombre} no admite parámetros."
        elif nombre == "TEXTO":
            if len(args) == 1 and 1 <= args[0] <= 4000:
                return TipoIR(nombre, args, f"NVARCHAR({args[0]})")
            mensaje = "TEXTO requiere un límite de 1 a 4000."
        elif nombre == "DECIMAL":
            if len(args) == 2 and 1 <= args[0] <= 18 and 0 <= args[1] <= args[0]:
                return TipoIR(nombre, args, f"NUMERIC({args[0]},{args[1]})")
            mensaje = "DECIMAL requiere precisión de 1 a 18 y escala de 0 a la precisión."
        else:
            mensaje = f"Tipo desconocido {nombre!r}."
        self.error("SEM_TIPO", mensaje, tipo.span)
        return None

    def validar_campos(self) -> None:
        for entidad, campos in self.campos.items():
            claves: list[CampoDecl] = []
            pk_valida = False
            for campo in campos.values():
                clave = entidad, campo.nombre
                mods: dict[str, ModificadorDecl] = {}
                for modificador in campo.modificadores:
                    if modificador.nombre in mods:
                        self.error("SEM_MODIFICADOR", f"Modificador repetido {modificador.nombre}.", modificador.span)
                    mods.setdefault(modificador.nombre, modificador)
                self.modificadores[clave] = mods

                tipo = self.resolver_tipo(campo.tipo)
                if tipo is not None:
                    self.tipos[clave] = tipo

                if "PK" in mods:
                    claves.append(campo)
                    pk_valida = (
                        campo.nombre == "id" and tipo is not None and tipo.nombre == "ENTERO"
                        and "AUTO" in mods and "FK" not in mods
                    )
                    if not pk_valida:
                        self.error("SEM_PK", "La clave primaria debe ser id: ENTERO PK AUTO.", campo.span)
                elif "AUTO" in mods:
                    self.error("SEM_PK", "AUTO se admite únicamente en la clave primaria.", mods["AUTO"].span)

                if "UNICO" in mods and "PK" not in mods:
                    if "REQUERIDO" not in mods:
                        self.error("SEM_UNICO", "UNICO exige REQUERIDO.", mods["UNICO"].span)
                    if tipo is not None and tipo.nombre == "TEXTO" and tipo.argumentos[0] > 450:
                        self.error("SEM_UNICO", "Un TEXTO UNICO admite hasta 450 unidades UTF-16.", campo.tipo.span)

            if len(claves) != 1:
                self.error(
                    "SEM_PK", f"{entidad} debe declarar exactamente una clave primaria id: ENTERO PK AUTO.",
                    self.entidades[entidad].span_nombre,
                )
            elif pk_valida:
                self.pk_validas.add(entidad)

    def resolver_fks(self) -> None:
        for clave, mods in self.modificadores.items():
            if "FK" not in mods:
                continue
            referencia = mods["FK"].referencia
            destino = self.campos.get(referencia.entidad)
            if destino is None or referencia.campo not in destino:
                self.error(
                    "SEM_FK", f"No existe el destino {referencia.entidad}.{referencia.campo}.", referencia.span,
                )
                continue
            if referencia.campo != "id" or referencia.entidad not in self.pk_validas:
                self.error("SEM_FK", "La FK debe referenciar la clave primaria id del destino.", referencia.span)
                continue
            tipo = self.tipos.get(clave)
            if tipo is None:
                continue
            if (
                tipo.nombre != "ENTERO" or "REQUERIDO" not in mods
                or {"UNICO", "PK", "AUTO"} & mods.keys()
            ):
                self.error("SEM_FK", "Una FK debe ser ENTERO REQUERIDO y no admite UNICO, PK ni AUTO.", mods["FK"].span)
                continue
            self.fks[clave] = ClaveForaneaIR(
                referencia.entidad, self.slugs[referencia.entidad], referencia.campo,
            )

    def resolver_relaciones(self) -> list[tuple[RelacionIR, RelacionDecl]]:
        resueltas: list[tuple[RelacionIR, RelacionDecl]] = []
        vistas: set[tuple[str, str]] = set()
        for relacion in self.ast.relaciones:
            clave = relacion.hija, relacion.campo
            if clave in vistas:
                self.error(
                    "SEM_RELACION", f"{relacion.hija}.{relacion.campo} ya se usó en otra relación.", relacion.span,
                )
                continue
            vistas.add(clave)
            cardinalidad_valida = relacion.cardinalidad == ("1", "N")
            if not cardinalidad_valida:
                self.error("SEM_RELACION", "La única cardinalidad admitida es 1:N.", relacion.span_cardinalidad)
            padre_existe = relacion.padre in self.entidades
            hija_existe = relacion.hija in self.entidades
            fk = self.modificadores.get(clave, {}).get("FK")
            if not padre_existe and (fk is None or fk.referencia.entidad != relacion.padre):
                self.error("SEM_RELACION", f"No existe la entidad padre {relacion.padre!r}.", relacion.span_padre)
            if not hija_existe:
                self.error("SEM_RELACION", f"No existe la entidad hija {relacion.hija!r}.", relacion.span_hija)
            if not padre_existe or not hija_existe:
                continue
            if relacion.padre == relacion.hija:
                self.error("SEM_RELACION", "No se admiten relaciones autorreferentes.", relacion.span)
                continue
            if fk is None:
                self.error("SEM_RELACION", f"POR requiere una FK de {relacion.hija}.", relacion.span_campo)
                continue
            resuelta = self.fks.get(clave)
            if resuelta is None:
                continue
            if resuelta.entidad != relacion.padre:
                self.error(
                    "SEM_RELACION", f"La FK de {relacion.hija}.{relacion.campo} apunta a "
                    f"{resuelta.entidad!r} en lugar de {relacion.padre!r}.", relacion.span_campo,
                )
                continue
            if cardinalidad_valida:
                resueltas.append((RelacionIR(relacion.padre, relacion.hija, relacion.campo), relacion))

        for clave in self.fks:
            if clave not in vistas:
                self.error(
                    "SEM_RELACION", f"La FK {clave[0]}.{clave[1]} requiere una declaración RELACION.",
                    self.modificadores[clave]["FK"].span,
                )
        return resueltas

    def ordenar_entidades(self, relaciones: list[tuple[RelacionIR, RelacionDecl]]) -> tuple[str, ...]:
        entradas: dict[str, list[RelacionDecl]] = {nombre: [] for nombre in self.entidades}
        salidas: dict[str, list[str]] = {nombre: [] for nombre in self.entidades}
        for relacion, declaracion in relaciones:
            entradas[relacion.hija].append(declaracion)
            salidas[relacion.padre].append(relacion.hija)
        pendientes = {nombre: len(aristas) for nombre, aristas in entradas.items()}
        libres = deque(nombre for nombre, cantidad in pendientes.items() if cantidad == 0)
        orden: list[str] = []
        while libres:
            padre = libres.popleft()
            orden.append(padre)
            for hija in salidas[padre]:
                pendientes[hija] -= 1
                if pendientes[hija] == 0:
                    libres.append(hija)

        if len(orden) != len(self.entidades):
            # Sigue aristas de entrada del subgrafo bloqueado hasta cerrar un ciclo.
            nombre = next(nombre for nombre, cantidad in pendientes.items() if cantidad)
            visitados: dict[str, int] = {}
            recorrido: list[str] = []
            while nombre not in visitados:
                visitados[nombre] = len(recorrido)
                recorrido.append(nombre)
                arista = next(arista for arista in entradas[nombre] if pendientes[arista.padre])
                nombre = arista.padre
            ciclo = list(reversed(recorrido[visitados[nombre]:] + [nombre]))
            self.error("SEM_RELACION", f"Ciclo de dependencias: {' -> '.join(ciclo)}.", arista.span)

        return tuple(orden)

    def construir_ir(self, relaciones: tuple[RelacionIR, ...], orden: tuple[str, ...]) -> ProyectoIR:
        entidades = []
        for nombre, campos in self.campos.items():
            slug = self.slugs[nombre]
            campos_ir = []
            for campo in campos:
                clave = nombre, campo
                mods = self.modificadores[clave]
                pk = "PK" in mods
                campos_ir.append(CampoIR(
                    campo, self.tipos[clave], pk, "AUTO" in mods, pk or "REQUERIDO" in mods,
                    pk or "UNICO" in mods, self.fks.get(clave),
                ))
            entidades.append(EntidadIR(nombre, slug, slug, f"/{slug}", tuple(campos_ir)))
        return ProyectoIR(self.ast.nombre, tuple(entidades), relaciones, orden)

    def analizar(self) -> ResultadoSemantico:
        simbolos = self.registrar_simbolos()
        self.validar_campos()
        self.resolver_fks()
        resueltas = self.resolver_relaciones()
        orden = self.ordenar_entidades(resueltas)
        ir = None
        if not self.diagnosticos:
            ir = self.construir_ir(tuple(relacion for relacion, _ in resueltas), orden)
        return ResultadoSemantico(simbolos, ir, tuple(self.diagnosticos))


def validar(ast: ProyectoDecl) -> ResultadoSemantico:
    return AnalizadorSemantico(ast).analizar()
