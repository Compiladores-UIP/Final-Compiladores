from datetime import datetime, timezone

import sqlalchemy as sa
from flask_login import UserMixin
from sqlalchemy.dialects import mssql
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column


class Base(DeclarativeBase):
    pass


def ahora() -> datetime:
    return datetime.now(timezone.utc).replace(tzinfo=None)


TEXTO = sa.UnicodeText().with_variant(mssql.NVARCHAR(None), "mssql")
FECHA = sa.DateTime().with_variant(mssql.DATETIME2(), "mssql")


class Usuario(UserMixin, Base):
    __tablename__ = "cat_usuario"
    __table_args__ = (
        sa.UniqueConstraint("usuario", name="uq_cat_usuario_nombre"),
        sa.CheckConstraint("rol IN ('Administrador', 'Operador')", name="ck_cat_usuario_rol"),
    )

    id: Mapped[int] = mapped_column(primary_key=True)
    usuario: Mapped[str] = mapped_column(sa.Unicode(64))
    password_hash: Mapped[str] = mapped_column(sa.String(255))
    rol: Mapped[str] = mapped_column(sa.String(20))
    activo: Mapped[bool] = mapped_column(default=True)

    @property
    def is_active(self) -> bool:
        return self.activo


class Proyecto(Base):
    __tablename__ = "cat_proyecto"
    __table_args__ = (
        sa.CheckConstraint("estado IN ('borrador', 'con_historial')", name="ck_cat_proyecto_estado"),
    )

    id: Mapped[int] = mapped_column(primary_key=True)
    nombre: Mapped[str] = mapped_column(sa.Unicode(120))
    creado: Mapped[datetime] = mapped_column(FECHA, default=ahora)
    actualizado: Mapped[datetime] = mapped_column(FECHA, default=ahora)
    estado: Mapped[str] = mapped_column(sa.String(20), default="borrador")
    version_actual: Mapped[int] = mapped_column(default=1)


class FuenteVersion(Base):
    __tablename__ = "cat_fuente_version"
    __table_args__ = (
        sa.UniqueConstraint("proyecto_id", "numero", name="uq_cat_fuente_version"),
    )

    id: Mapped[int] = mapped_column(primary_key=True)
    proyecto_id: Mapped[int] = mapped_column(sa.ForeignKey("cat_proyecto.id", name="fk_cat_fuente_proyecto"))
    numero: Mapped[int]
    texto: Mapped[str] = mapped_column(TEXTO)
    sha256: Mapped[str] = mapped_column(sa.String(64))
    creado: Mapped[datetime] = mapped_column(FECHA, default=ahora)


class Compilacion(Base):
    __tablename__ = "cat_compilacion"
    __table_args__ = (
        sa.UniqueConstraint("carpeta", name="uq_cat_compilacion_carpeta"),
        sa.CheckConstraint("estado IN ('en_proceso', 'exito', 'error')", name="ck_cat_compilacion_estado"),
    )

    id: Mapped[int] = mapped_column(primary_key=True)
    fuente_id: Mapped[int] = mapped_column(
        sa.ForeignKey("cat_fuente_version.id", name="fk_cat_compilacion_fuente"), index=True,
    )
    carpeta: Mapped[str] = mapped_column(sa.String(32))
    estado: Mapped[str] = mapped_column(sa.String(12), default="en_proceso")
    fase: Mapped[str] = mapped_column(sa.String(24), default="analisis")
    iniciada: Mapped[datetime] = mapped_column(FECHA, default=ahora)
    finalizada: Mapped[datetime | None] = mapped_column(FECHA)
    inspeccion_json: Mapped[str | None] = mapped_column(TEXTO)


class Diagnostico(Base):
    __tablename__ = "cat_diagnostico"

    id: Mapped[int] = mapped_column(primary_key=True)
    compilacion_id: Mapped[int] = mapped_column(
        sa.ForeignKey("cat_compilacion.id", name="fk_cat_diagnostico_compilacion"), index=True,
    )
    fase: Mapped[str] = mapped_column(sa.String(24))
    codigo: Mapped[str] = mapped_column(sa.String(40))
    mensaje: Mapped[str] = mapped_column(TEXTO)
    linea: Mapped[int | None]
    columna: Mapped[int | None]


class Artefacto(Base):
    __tablename__ = "cat_artefacto"
    __table_args__ = (
        sa.UniqueConstraint("compilacion_id", "ruta", name="uq_cat_artefacto_ruta"),
    )

    id: Mapped[int] = mapped_column(primary_key=True)
    compilacion_id: Mapped[int] = mapped_column(
        sa.ForeignKey("cat_compilacion.id", name="fk_cat_artefacto_compilacion"),
    )
    ruta: Mapped[str] = mapped_column(sa.Unicode(360))
    tamano: Mapped[int]
    sha256: Mapped[str] = mapped_column(sa.String(64))
