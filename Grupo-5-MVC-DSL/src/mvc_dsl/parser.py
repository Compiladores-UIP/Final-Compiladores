"""Parser descendente recursivo con un único token de anticipación."""

from dataclasses import dataclass

from .ast_nodes import (
    CampoDecl, EntidadDecl, ModificadorDecl, ProyectoDecl, ReferenciaDecl, RelacionDecl, TipoDecl,
)
from .diagnosticos import Diagnostico
from .tokens import ClaseToken as T
from .tokens import Token


MODIFICADORES = (T.PK, T.AUTO, T.REQUERIDO, T.UNICO, T.FK)


class ErrorSintaxis(Exception):
    def __init__(self, diagnostico: Diagnostico):
        super().__init__(diagnostico.mensaje)
        self.diagnostico = diagnostico


@dataclass(frozen=True, slots=True)
class ResultadoSintactico:
    ast: ProyectoDecl | None
    diagnosticos: tuple[Diagnostico, ...]


class Parser:
    def __init__(self, tokens: tuple[Token, ...]):
        self.tokens = tokens
        self.indice = 0

    @property
    def actual(self) -> Token:
        return self.tokens[self.indice]

    def esperar(self, *opciones: T) -> Token:
        actual = self.actual
        if actual.tipo in opciones:
            self.indice += 1
            return actual
        esperado = " o ".join(opcion.value for opcion in opciones)
        encontrado = "EOF" if actual.tipo == T.EOF else repr(actual.lexema)
        raise ErrorSintaxis(Diagnostico(
            "sintaxis", "SIN_ESPERADO",
            f"Se esperaba {esperado} y se encontró {encontrado}.", actual.span,
            actual.lexema if actual.tipo != T.EOF else "EOF", esperado,
        ))

    def programa(self) -> ProyectoDecl:
        inicio = self.esperar(T.PROYECTO)
        nombre = self.esperar(T.IDENT)
        self.esperar(T.LLAVE_ABRE)
        declaraciones = [self.declaracion()]
        while self.actual.tipo in (T.ENTIDAD, T.RELACION):
            declaraciones.append(self.declaracion())
        cierre = self.esperar(T.LLAVE_CIERRA)
        self.esperar(T.EOF)
        return ProyectoDecl(nombre.lexema, tuple(declaraciones), nombre.span, inicio.span.hasta(cierre.span))

    def declaracion(self) -> EntidadDecl | RelacionDecl:
        inicio = self.esperar(T.ENTIDAD, T.RELACION)
        if inicio.tipo == T.ENTIDAD:
            return self.entidad(inicio)
        return self.relacion(inicio)

    def entidad(self, inicio: Token) -> EntidadDecl:
        nombre = self.esperar(T.IDENT)
        self.esperar(T.LLAVE_ABRE)
        campos = [self.campo()]
        while self.actual.tipo == T.IDENT:
            campos.append(self.campo())
        cierre = self.esperar(T.LLAVE_CIERRA)
        return EntidadDecl(nombre.lexema, tuple(campos), nombre.span, inicio.span.hasta(cierre.span))

    def campo(self) -> CampoDecl:
        nombre = self.esperar(T.IDENT)
        self.esperar(T.DOS_PUNTOS)
        tipo = self.tipo()
        modificadores = []
        while self.actual.tipo in MODIFICADORES:
            modificadores.append(self.modificador())
        cierre = self.esperar(T.PUNTO_COMA)
        return CampoDecl(nombre.lexema, tipo, tuple(modificadores), nombre.span, nombre.span.hasta(cierre.span))

    def tipo(self) -> TipoDecl:
        nombre = self.esperar(T.IDENT)
        if self.actual.tipo != T.PAREN_ABRE:
            return TipoDecl(nombre.lexema, (), nombre.span)
        self.esperar(T.PAREN_ABRE)
        argumentos = [self.esperar(T.INT).lexema]
        if self.actual.tipo == T.COMA:
            self.esperar(T.COMA)
            argumentos.append(self.esperar(T.INT).lexema)
        cierre = self.esperar(T.PAREN_CIERRA)
        return TipoDecl(nombre.lexema, tuple(argumentos), nombre.span.hasta(cierre.span))

    def modificador(self) -> ModificadorDecl:
        inicio = self.esperar(*MODIFICADORES)
        if inicio.tipo != T.FK:
            return ModificadorDecl(inicio.lexema, None, inicio.span)
        entidad = self.esperar(T.IDENT)
        self.esperar(T.PUNTO)
        campo = self.esperar(T.IDENT)
        referencia = ReferenciaDecl(entidad.lexema, campo.lexema, entidad.span.hasta(campo.span))
        return ModificadorDecl(inicio.lexema, referencia, inicio.span.hasta(campo.span))

    def relacion(self, inicio: Token) -> RelacionDecl:
        padre = self.esperar(T.IDENT)
        origen = self.esperar(T.INT, T.IDENT)
        self.esperar(T.DOS_PUNTOS)
        destino = self.esperar(T.INT, T.IDENT)
        hija = self.esperar(T.IDENT)
        self.esperar(T.POR)
        campo = self.esperar(T.IDENT)
        cierre = self.esperar(T.PUNTO_COMA)
        return RelacionDecl(
            padre.lexema, hija.lexema, campo.lexema, (origen.lexema, destino.lexema),
            padre.span, hija.span, campo.span, origen.span.hasta(destino.span),
            inicio.span.hasta(cierre.span),
        )


def parsear(tokens: tuple[Token, ...]) -> ResultadoSintactico:
    try:
        return ResultadoSintactico(Parser(tokens).programa(), ())
    except ErrorSintaxis as error:
        return ResultadoSintactico(None, (error.diagnostico,))
