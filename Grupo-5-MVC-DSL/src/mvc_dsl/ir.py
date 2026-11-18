"""Contrato normalizado entre la semántica y la generación."""

from dataclasses import asdict, dataclass


@dataclass(frozen=True, slots=True)
class TipoIR:
    nombre: str
    argumentos: tuple[int, ...]
    sql: str


@dataclass(frozen=True, slots=True)
class ClaveForaneaIR:
    entidad: str
    tabla: str
    campo: str


@dataclass(frozen=True, slots=True)
class CampoIR:
    nombre: str
    tipo: TipoIR
    pk: bool
    auto: bool
    requerido: bool
    unico: bool
    fk: ClaveForaneaIR | None

    def a_dict(self) -> dict:
        resultado = asdict(self)
        resultado["tipo"]["argumentos"] = list(self.tipo.argumentos)
        return resultado


@dataclass(frozen=True, slots=True)
class EntidadIR:
    nombre: str
    slug: str
    tabla: str
    ruta: str
    campos: tuple[CampoIR, ...]

    def a_dict(self) -> dict:
        return {
            "nombre": self.nombre, "slug": self.slug, "tabla": self.tabla, "ruta": self.ruta,
            "campos": [campo.a_dict() for campo in self.campos],
        }


@dataclass(frozen=True, slots=True)
class RelacionIR:
    padre: str
    hija: str
    campo: str
    cardinalidad: str = "1:N"


@dataclass(frozen=True, slots=True)
class ProyectoIR:
    nombre: str
    entidades: tuple[EntidadIR, ...]
    relaciones: tuple[RelacionIR, ...]
    orden_creacion: tuple[str, ...]

    def a_dict(self) -> dict:
        return {
            "nombre": self.nombre,
            "entidades": [entidad.a_dict() for entidad in self.entidades],
            "relaciones": [asdict(relacion) for relacion in self.relaciones],
            "orden_creacion": list(self.orden_creacion),
        }
