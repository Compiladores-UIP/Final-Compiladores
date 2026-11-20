"""Declaraciones sintácticas sin normalización de nombres ni resolución de tipos."""

from dataclasses import asdict, dataclass, fields

from .diagnosticos import Span


class Nodo:
    __slots__ = ()

    def a_dict(self) -> dict:
        return {
            "nodo": type(self).__name__,
            **{campo.name: _serializar(getattr(self, campo.name)) for campo in fields(self)},
        }


def _serializar(valor):
    if isinstance(valor, Nodo):
        return valor.a_dict()
    if isinstance(valor, Span):
        return asdict(valor)
    if isinstance(valor, tuple):
        return [_serializar(elemento) for elemento in valor]
    return valor


@dataclass(frozen=True, slots=True)
class TipoDecl(Nodo):
    nombre: str
    argumentos: tuple[str, ...]
    span: Span


@dataclass(frozen=True, slots=True)
class ReferenciaDecl(Nodo):
    entidad: str
    campo: str
    span: Span


@dataclass(frozen=True, slots=True)
class ModificadorDecl(Nodo):
    nombre: str
    referencia: ReferenciaDecl | None
    span: Span


@dataclass(frozen=True, slots=True)
class CampoDecl(Nodo):
    nombre: str
    tipo: TipoDecl
    modificadores: tuple[ModificadorDecl, ...]
    span_nombre: Span
    span: Span


@dataclass(frozen=True, slots=True)
class EntidadDecl(Nodo):
    nombre: str
    campos: tuple[CampoDecl, ...]
    span_nombre: Span
    span: Span


@dataclass(frozen=True, slots=True)
class RelacionDecl(Nodo):
    padre: str
    hija: str
    campo: str
    cardinalidad: tuple[str, str]
    span_padre: Span
    span_hija: Span
    span_campo: Span
    span_cardinalidad: Span
    span: Span


@dataclass(frozen=True, slots=True)
class ProyectoDecl(Nodo):
    nombre: str
    declaraciones: tuple[EntidadDecl | RelacionDecl, ...]
    span_nombre: Span
    span: Span

    @property
    def entidades(self) -> tuple[EntidadDecl, ...]:
        return tuple(nodo for nodo in self.declaraciones if isinstance(nodo, EntidadDecl))

    @property
    def relaciones(self) -> tuple[RelacionDecl, ...]:
        return tuple(nodo for nodo in self.declaraciones if isinstance(nodo, RelacionDecl))
