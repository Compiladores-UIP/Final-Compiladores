from __future__ import annotations

import datetime as _datetime
import decimal as _decimal

import sqlalchemy as _sa
from sqlalchemy import orm as _orm

from .. import db


class Libro(db.Base):
    __tablename__ = "libro"
    __table_args__ = (
        {"sqlite_autoincrement": True},
    )

    id: _orm.Mapped[int] = _orm.mapped_column(_sa.Integer(), _sa.Identity(), primary_key=True)
    titulo: _orm.Mapped[str] = _orm.mapped_column(
        _sa.Unicode(180), nullable=False,
    )
    anio: _orm.Mapped[int | None] = _orm.mapped_column(
        _sa.Integer(), nullable=True,
    )
    precio: _orm.Mapped[_decimal.Decimal] = _orm.mapped_column(
        _sa.Numeric(10, 2), nullable=False,
    )
    disponible: _orm.Mapped[bool] = _orm.mapped_column(
        _sa.Boolean(), nullable=False,
    )
    fecha_publicacion: _orm.Mapped[_datetime.date | None] = _orm.mapped_column(
        _sa.DATE(), nullable=True,
    )
    autor_id: _orm.Mapped[int] = _orm.mapped_column(
        _sa.ForeignKey(
            "autor.id",
            name="fk_libro_autor_id", ondelete="NO ACTION",
        ),
        nullable=False,
    )
    _rel_autor_id = _orm.relationship("Autor")

    @property
    def _etiqueta(self):
        return self.titulo or f"Libro #{self.id}"
