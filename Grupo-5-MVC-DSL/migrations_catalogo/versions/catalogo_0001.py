"""Esquema inicial del catálogo y su historial."""

import sqlalchemy as sa
from alembic import op
from sqlalchemy.dialects import mssql


revision = "catalogo_0001"
down_revision = None
branch_labels = None
depends_on = None

texto = sa.UnicodeText().with_variant(mssql.NVARCHAR(None), "mssql")
fecha = sa.DateTime().with_variant(mssql.DATETIME2(), "mssql")


def upgrade() -> None:
    op.create_table(
        "cat_usuario",
        sa.Column("id", sa.Integer(), primary_key=True),
        sa.Column("usuario", sa.Unicode(64), nullable=False),
        sa.Column("password_hash", sa.String(255), nullable=False),
        sa.Column("rol", sa.String(20), nullable=False),
        sa.Column("activo", sa.Boolean(), nullable=False),
        sa.UniqueConstraint("usuario", name="uq_cat_usuario_nombre"),
        sa.CheckConstraint("rol IN ('Administrador', 'Operador')", name="ck_cat_usuario_rol"),
    )
    op.create_table(
        "cat_proyecto",
        sa.Column("id", sa.Integer(), primary_key=True),
        sa.Column("nombre", sa.Unicode(120), nullable=False),
        sa.Column("creado", fecha, nullable=False),
        sa.Column("actualizado", fecha, nullable=False),
        sa.Column("estado", sa.String(20), nullable=False),
        sa.Column("version_actual", sa.Integer(), nullable=False),
        sa.CheckConstraint("estado IN ('borrador', 'con_historial')", name="ck_cat_proyecto_estado"),
    )
    op.create_table(
        "cat_fuente_version",
        sa.Column("id", sa.Integer(), primary_key=True),
        sa.Column("proyecto_id", sa.Integer(), nullable=False),
        sa.Column("numero", sa.Integer(), nullable=False),
        sa.Column("texto", texto, nullable=False),
        sa.Column("sha256", sa.String(64), nullable=False),
        sa.Column("creado", fecha, nullable=False),
        sa.ForeignKeyConstraint(["proyecto_id"], ["cat_proyecto.id"], name="fk_cat_fuente_proyecto"),
        sa.UniqueConstraint("proyecto_id", "numero", name="uq_cat_fuente_version"),
    )
    op.create_table(
        "cat_compilacion",
        sa.Column("id", sa.Integer(), primary_key=True),
        sa.Column("fuente_id", sa.Integer(), nullable=False),
        sa.Column("carpeta", sa.String(32), nullable=False),
        sa.Column("estado", sa.String(12), nullable=False),
        sa.Column("fase", sa.String(24), nullable=False),
        sa.Column("iniciada", fecha, nullable=False),
        sa.Column("finalizada", fecha, nullable=True),
        sa.Column("inspeccion_json", texto, nullable=True),
        sa.ForeignKeyConstraint(["fuente_id"], ["cat_fuente_version.id"], name="fk_cat_compilacion_fuente"),
        sa.UniqueConstraint("carpeta", name="uq_cat_compilacion_carpeta"),
        sa.CheckConstraint("estado IN ('en_proceso', 'exito', 'error')", name="ck_cat_compilacion_estado"),
    )
    op.create_index("ix_cat_compilacion_fuente_id", "cat_compilacion", ["fuente_id"])
    op.create_table(
        "cat_diagnostico",
        sa.Column("id", sa.Integer(), primary_key=True),
        sa.Column("compilacion_id", sa.Integer(), nullable=False),
        sa.Column("fase", sa.String(24), nullable=False),
        sa.Column("codigo", sa.String(40), nullable=False),
        sa.Column("mensaje", texto, nullable=False),
        sa.Column("linea", sa.Integer(), nullable=True),
        sa.Column("columna", sa.Integer(), nullable=True),
        sa.ForeignKeyConstraint(["compilacion_id"], ["cat_compilacion.id"], name="fk_cat_diagnostico_compilacion"),
    )
    op.create_index("ix_cat_diagnostico_compilacion_id", "cat_diagnostico", ["compilacion_id"])
    op.create_table(
        "cat_artefacto",
        sa.Column("id", sa.Integer(), primary_key=True),
        sa.Column("compilacion_id", sa.Integer(), nullable=False),
        sa.Column("ruta", sa.Unicode(360), nullable=False),
        sa.Column("tamano", sa.Integer(), nullable=False),
        sa.Column("sha256", sa.String(64), nullable=False),
        sa.ForeignKeyConstraint(["compilacion_id"], ["cat_compilacion.id"], name="fk_cat_artefacto_compilacion"),
        sa.UniqueConstraint("compilacion_id", "ruta", name="uq_cat_artefacto_ruta"),
    )


def downgrade() -> None:
    op.drop_table("cat_artefacto")
    op.drop_table("cat_diagnostico")
    op.drop_table("cat_compilacion")
    op.drop_table("cat_fuente_version")
    op.drop_table("cat_proyecto")
    op.drop_table("cat_usuario")
