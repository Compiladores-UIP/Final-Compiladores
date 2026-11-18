from __future__ import annotations


import sqlalchemy as _sa
from sqlalchemy import orm as _orm

from .. import db


class Categoria(db.Base):
    __tablename__ = "categoria"
    __table_args__ = (
        _sa.UniqueConstraint("nombre", name="uq_categoria_nombre"),
        {"sqlite_autoincrement": True},
    )

    id: _orm.Mapped[int] = _orm.mapped_column(_sa.Integer(), _sa.Identity(), primary_key=True)
    nombre: _orm.Mapped[str] = _orm.mapped_column(
        _sa.Unicode(80), nullable=False,
    )

    @property
    def _etiqueta(self):
        return self.nombre or f"Categoria #{self.id}"
