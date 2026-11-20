"""Esquema inicial de inventario."""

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
        "categoria",
        sa.Column("id", sa.Integer(), sa.Identity(), primary_key=True),
        sa.Column("nombre", sa.Unicode(80), nullable=False),
        sa.UniqueConstraint("nombre", name="uq_categoria_nombre"),
        sqlite_autoincrement=True,
    )
    op.create_table(
        "producto",
        sa.Column("id", sa.Integer(), sa.Identity(), primary_key=True),
        sa.Column("sku", sa.Unicode(32), nullable=False),
        sa.Column("descripcion", sa.Unicode(200), nullable=True),
        sa.Column("existencias", sa.Integer(), nullable=False),
        sa.Column("categoria_id", sa.Integer(), nullable=False),
        sa.UniqueConstraint("sku", name="uq_producto_sku"),
        sa.ForeignKeyConstraint(
            ["categoria_id"], ["categoria.id"],
            name="fk_producto_categoria_id", ondelete="NO ACTION",
        ),
        sqlite_autoincrement=True,
    )


def downgrade():
    op.drop_table("producto")
    op.drop_table("categoria")
    op.drop_table("mvc_usuario")
