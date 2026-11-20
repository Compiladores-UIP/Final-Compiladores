from __future__ import annotations


import sqlalchemy as _sa
from sqlalchemy import orm as _orm

from .. import db


class Producto(db.Base):
    __tablename__ = "producto"
    __table_args__ = (
        _sa.UniqueConstraint("sku", name="uq_producto_sku"),
        {"sqlite_autoincrement": True},
    )

    id: _orm.Mapped[int] = _orm.mapped_column(_sa.Integer(), _sa.Identity(), primary_key=True)
    sku: _orm.Mapped[str] = _orm.mapped_column(
        _sa.Unicode(32), nullable=False,
    )
    descripcion: _orm.Mapped[str | None] = _orm.mapped_column(
        _sa.Unicode(200), nullable=True,
    )
    existencias: _orm.Mapped[int] = _orm.mapped_column(
        _sa.Integer(), nullable=False,
    )
    categoria_id: _orm.Mapped[int] = _orm.mapped_column(
        _sa.ForeignKey(
            "categoria.id",
            name="fk_producto_categoria_id", ondelete="NO ACTION",
        ),
        nullable=False,
    )
    _rel_categoria_id = _orm.relationship("Categoria")

    @property
    def _etiqueta(self):
        return self.sku or f"Producto #{self.id}"
