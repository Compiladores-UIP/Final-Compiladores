import os

from alembic import context

from app_mvc import db, modelos

url = os.environ.get("MVC_MIGRATION_DATABASE_URL") or os.environ.get("MVC_DATABASE_URL")
if not url:
    raise SystemExit("Configure MVC_MIGRATION_DATABASE_URL o MVC_DATABASE_URL antes de migrar.")
if context.is_offline_mode():
    context.configure(
        url=url,
        target_metadata=db.Base.metadata,
        literal_binds=True,
        dialect_opts={"paramstyle": "named"},
    )
    with context.begin_transaction():
        context.run_migrations()
else:
    engine = db.motor(url)
    try:
        with engine.connect() as conexion:
            context.configure(connection=conexion, target_metadata=db.Base.metadata)
            with context.begin_transaction():
                context.run_migrations()
    finally:
        engine.dispose()
