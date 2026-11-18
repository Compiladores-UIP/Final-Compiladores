"""Análisis léxico en una pasada, con desplazamientos sobre la fuente LF."""

import re
from dataclasses import dataclass

from .diagnosticos import Diagnostico, Span
from .tokens import PALABRAS, SIGNOS, ClaseToken, Token


IDENTIFICADOR = re.compile(r"[A-Za-z_][A-Za-z0-9_]*")
ENTERO = re.compile(r"[0-9]+")


@dataclass(frozen=True, slots=True)
class ResultadoLexico:
    fuente: str
    tokens: tuple[Token, ...]
    diagnosticos: tuple[Diagnostico, ...]


def normalizar_fuente(fuente: str) -> str:
    return fuente.replace("\r\n", "\n").replace("\r", "\n")


def tokenizar(texto: str) -> ResultadoLexico:
    fuente = normalizar_fuente(texto)
    tokens: list[Token] = []
    diagnosticos: list[Diagnostico] = []
    posicion, linea, columna = 0, 1, 1
    while posicion < len(fuente):
        caracter = fuente[posicion]
        if caracter == "\n":
            posicion += 1
            linea += 1
            columna = 1
            continue
        if caracter in " \t\v\f":
            posicion += 1
            columna += 1
            continue
        if fuente.startswith("//", posicion):
            siguiente_linea = fuente.find("\n", posicion)
            fin = len(fuente) if siguiente_linea == -1 else siguiente_linea
            columna += fin - posicion
            posicion = fin
            continue

        tipo = SIGNOS.get(caracter)
        fin = posicion + 1
        identificador = IDENTIFICADOR.match(fuente, posicion)
        entero = ENTERO.match(fuente, posicion)
        if identificador:
            fin = identificador.end()
            tipo = PALABRAS.get(identificador.group(), ClaseToken.IDENT)
        elif entero:
            fin = entero.end()
            tipo = ClaseToken.INT

        lexema = fuente[posicion:fin]
        columna_fin = columna + len(lexema)
        span = Span(posicion, fin, linea, columna, linea, columna_fin)
        if tipo is None:
            diagnosticos.append(Diagnostico(
                "lexico", "LEX_CARACTER", f"Carácter ilegal {lexema!r}.", span, lexema,
            ))
        else:
            tokens.append(Token(tipo, lexema, span))
        posicion, columna = fin, columna_fin

    tokens.append(Token(ClaseToken.EOF, "", Span(posicion, posicion, linea, columna, linea, columna)))
    return ResultadoLexico(fuente, tuple(tokens), tuple(diagnosticos))
