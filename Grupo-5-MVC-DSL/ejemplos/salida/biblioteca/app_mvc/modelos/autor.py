from __future__ import annotations


import sqlalchemy as _sa
from sqlalchemy import orm as _orm

from .. import db


class Autor(db.Base):
    __tablename__ = "autor"
    __table_args__ = (
        _sa.UniqueConstraint("correo", name="uq_autor_correo"),
        {"sqlite_autoincrement": True},
    )

    id: _orm.Mapped[int] = _orm.mapped_column(_sa.Integer(), _sa.Identity(), primary_key=True)
    nombre: _orm.Mapped[str] = _orm.mapped_column(
        _sa.Unicode(120), nullable=False,
    )
    correo: _orm.Mapped[str] = _orm.mapped_column(
        _sa.Unicode(160), nullable=False,
    )

    @property
    def _etiqueta(self):
        return self.nombre or f"Autor #{self.id}"
