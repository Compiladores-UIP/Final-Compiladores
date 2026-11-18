"""Interfaz del compilador, independiente de Flask y de la persistencia."""

from dataclasses import dataclass

from .ast_nodes import ProyectoDecl
from .diagnosticos import Diagnostico
from .ir import ProyectoIR
from .lexer import tokenizar
from .parser import parsear
from .semantica import TablaSimbolos, validar
from .tokens import Token

__all__ = ["Analisis", "analizar"]


@dataclass(frozen=True, slots=True)
class Analisis:
    fuente: str
    origen: str
    tokens: tuple[Token, ...]
    ast: ProyectoDecl | None
    simbolos: TablaSimbolos | None
    ir: ProyectoIR | None
    diagnosticos: tuple[Diagnostico, ...]

    @property
    def correcto(self) -> bool:
        return self.ir is not None

    def a_dict(self) -> dict:
        return {
            "fuente": self.fuente, "origen": self.origen,
            "tokens": [token.a_dict() for token in self.tokens],
            "ast": self.ast.a_dict() if self.ast is not None else None,
            "simbolos": self.simbolos.a_dict() if self.simbolos is not None else None,
            "ir": self.ir.a_dict() if self.ir is not None else None,
            "diagnosticos": [diagnostico.a_dict() for diagnostico in self.diagnosticos],
        }

    def formatear_diagnosticos(self) -> str:
        lineas = self.fuente.split("\n")
        return "\n".join(d.formatear(lineas[d.linea - 1], self.origen) for d in self.diagnosticos)


def analizar(texto: str, origen: str = "<memoria>") -> Analisis:
    lexico = tokenizar(texto)
    if lexico.diagnosticos:
        return Analisis(lexico.fuente, origen, lexico.tokens, None, None, None, lexico.diagnosticos)
    sintaxis = parsear(lexico.tokens)
    if sintaxis.ast is None:
        return Analisis(lexico.fuente, origen, lexico.tokens, None, None, None, sintaxis.diagnosticos)
    semantica = validar(sintaxis.ast)
    return Analisis(
        lexico.fuente, origen, lexico.tokens, sintaxis.ast,
        semantica.simbolos, semantica.ir, semantica.diagnosticos,
    )
