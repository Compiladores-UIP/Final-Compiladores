"""Posiciones y errores compartidos por las fases del compilador."""

from dataclasses import asdict, dataclass


@dataclass(frozen=True, slots=True)
class Span:
    inicio: int
    fin: int
    linea: int
    columna: int
    linea_fin: int
    columna_fin: int

    def hasta(self, ultimo: "Span") -> "Span":
        return Span(
            self.inicio, ultimo.fin, self.linea, self.columna,
            ultimo.linea_fin, ultimo.columna_fin,
        )


@dataclass(frozen=True, slots=True)
class Diagnostico:
    fase: str
    codigo: str
    mensaje: str
    span: Span
    encontrado: str | None = None
    esperado: str | None = None

    @property
    def linea(self) -> int:
        return self.span.linea

    @property
    def columna(self) -> int:
        return self.span.columna

    def a_dict(self) -> dict:
        return {**asdict(self), "linea": self.linea, "columna": self.columna}

    def formatear(self, linea: str, origen: str) -> str:
        inicio = self.columna - 1
        fin = self.span.columna_fin - 1 if self.linea == self.span.linea_fin else len(linea)
        desde = max(0, inicio - 40) if len(linea) > 120 else 0
        hasta = min(len(linea), desde + 120)
        prefijo = "..." if desde else ""
        sufijo = "..." if hasta < len(linea) else ""
        fragmento = prefijo + linea[desde:hasta].expandtabs(4) + sufijo
        sangria = len(prefijo) + len(linea[desde:inicio].expandtabs(4))
        ancho = max(1, len(linea[desde:min(fin, hasta)].expandtabs(4)) + len(prefijo) - sangria)
        return (
            f"{origen}:{self.linea}:{self.columna}: "
            f"{self.codigo} [{self.fase}] {self.mensaje}\n"
            f"  {fragmento}\n"
            f"  {' ' * sangria}{'^' * ancho}"
        )
