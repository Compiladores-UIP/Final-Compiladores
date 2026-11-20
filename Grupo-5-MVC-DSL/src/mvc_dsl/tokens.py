"""Vocabulario fijo del lexer; los nombres de tipo son identificadores."""

from dataclasses import asdict, dataclass
from enum import StrEnum

from .diagnosticos import Span


class ClaseToken(StrEnum):
    PROYECTO = "PROYECTO"
    ENTIDAD = "ENTIDAD"
    RELACION = "RELACION"
    POR = "POR"
    PK = "PK"
    AUTO = "AUTO"
    REQUERIDO = "REQUERIDO"
    UNICO = "UNICO"
    FK = "FK"
    IDENT = "IDENT"
    INT = "INT"
    LLAVE_ABRE = "{"
    LLAVE_CIERRA = "}"
    PAREN_ABRE = "("
    PAREN_CIERRA = ")"
    DOS_PUNTOS = ":"
    PUNTO_COMA = ";"
    COMA = ","
    PUNTO = "."
    EOF = "EOF"


PALABRAS = {
    clase.value: clase
    for clase in (
        ClaseToken.PROYECTO, ClaseToken.ENTIDAD, ClaseToken.RELACION, ClaseToken.POR,
        ClaseToken.PK, ClaseToken.AUTO, ClaseToken.REQUERIDO, ClaseToken.UNICO, ClaseToken.FK,
    )
}
SIGNOS = {
    clase.value: clase
    for clase in (
        ClaseToken.LLAVE_ABRE, ClaseToken.LLAVE_CIERRA, ClaseToken.PAREN_ABRE,
        ClaseToken.PAREN_CIERRA, ClaseToken.DOS_PUNTOS, ClaseToken.PUNTO_COMA,
        ClaseToken.COMA, ClaseToken.PUNTO,
    )
}


@dataclass(frozen=True, slots=True)
class Token:
    tipo: ClaseToken
    lexema: str
    span: Span

    @property
    def linea(self) -> int:
        return self.span.linea

    @property
    def columna(self) -> int:
        return self.span.columna

    def a_dict(self) -> dict:
        return {
            "tipo": self.tipo.value, "lexema": self.lexema, "span": asdict(self.span),
            "linea": self.linea, "columna": self.columna,
        }
