"""Esquema inicial de biblioteca."""

from alembic import op
import sqlalchemy as sa

revision = "0001"
down_revision = None
branch_labels = None
depends_on = None


def upgrade():
    op.create_table(
        "mvc_usuario",
        sa.Column("id", sa.Integer(), sa.Identity(), primary_key=True),
        sa.Column("nombre", sa.Unicode(80), nullable=False),
        sa.Column("contrasena_hash", sa.String(255), nullable=False),
        sa.Column("rol", sa.String(15), nullable=False),
        sa.Column("activo", sa.Boolean(), nullable=False),
        sa.UniqueConstraint("nombre", name="uq_mvc_usuario_nombre"),
        sa.CheckConstraint("rol IN ('administrador', 'operador')", name="ck_mvc_usuario_rol"),
        sqlite_autoincrement=True,
    )
    op.create_table(
        "autor",
        sa.Column("id", sa.Integer(), sa.Identity(), primary_key=True),
        sa.Column("nombre", sa.Unicode(120), nullable=False),
        sa.Column("correo", sa.Unicode(160), nullable=False),
        sa.UniqueConstraint("correo", name="uq_autor_correo"),
        sqlite_autoincrement=True,
    )
    op.create_table(
        "libro",
        sa.Column("id", sa.Integer(), sa.Identity(), primary_key=True),
        sa.Column("titulo", sa.Unicode(180), nullable=False),
        sa.Column("anio", sa.Integer(), nullable=True),
        sa.Column("precio", sa.Numeric(10, 2), nullable=False),
        sa.Column("disponible", sa.Boolean(), nullable=False),
        sa.Column("fecha_publicacion", sa.DATE(), nullable=True),
        sa.Column("autor_id", sa.Integer(), nullable=False),
        sa.ForeignKeyConstraint(
            ["autor_id"], ["autor.id"],
            name="fk_libro_autor_id", ondelete="NO ACTION",
        ),
        sqlite_autoincrement=True,
    )


def downgrade():
    op.drop_table("libro")
    op.drop_table("autor")
    op.drop_table("mvc_usuario")
