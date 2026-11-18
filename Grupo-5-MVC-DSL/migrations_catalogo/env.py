import os

from alembic import context
from sqlalchemy.engine import make_url

from catalogo.db import crear_motor
from catalogo.modelos import Base


def configurar():
    url = context.config.attributes.get("database_url")
    if url is None:
        url = os.environ.get("CATALOGO_MIGRATION_DATABASE_URL") or os.environ.get("CATALOGO_DATABASE_URL")
    if not url:
        raise RuntimeError("Configura CATALOGO_MIGRATION_DATABASE_URL o CATALOGO_DATABASE_URL.")
    return make_url(url)


url = configurar()
if context.is_offline_mode():
    context.configure(url=url, target_metadata=Base.metadata, literal_binds=True,
                      dialect_opts={"paramstyle": "named"}, compare_type=True)
    with context.begin_transaction():
        context.run_migrations()
else:
    motor = crear_motor(url)
    try:
        with motor.connect() as conexion:
            context.configure(connection=conexion, target_metadata=Base.metadata, compare_type=True)
            with context.begin_transaction():
                context.run_migrations()
    finally:
        motor.dispose()
