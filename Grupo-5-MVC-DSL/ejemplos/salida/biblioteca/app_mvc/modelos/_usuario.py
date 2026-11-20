import sqlalchemy as sa
from flask_login import UserMixin
from sqlalchemy.orm import Mapped, mapped_column

from ..db import Base


class Usuario(UserMixin, Base):
    __tablename__ = "mvc_usuario"
    __table_args__ = (
        sa.UniqueConstraint("nombre", name="uq_mvc_usuario_nombre"),
        sa.CheckConstraint("rol IN ('administrador', 'operador')", name="ck_mvc_usuario_rol"),
        {"sqlite_autoincrement": True},
    )

    id: Mapped[int] = mapped_column(sa.Identity(), primary_key=True)
    nombre: Mapped[str] = mapped_column(sa.Unicode(80))
    contrasena_hash: Mapped[str] = mapped_column(sa.String(255))
    rol: Mapped[str] = mapped_column(sa.String(15))
    activo: Mapped[bool] = mapped_column()

    @property
    def is_active(self):
        return self.activo
