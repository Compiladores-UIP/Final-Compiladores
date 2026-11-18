from flask import current_app, g
from sqlalchemy import create_engine, event
from sqlalchemy.orm import DeclarativeBase, Session


class Base(DeclarativeBase):
    pass


def motor(url):
    engine = create_engine(url, pool_pre_ping=True, hide_parameters=True)
    if engine.dialect.name == "sqlite":
        @event.listens_for(engine, "connect")
        def activar_fk(conexion, _registro):
            cursor = conexion.cursor()
            try:
                cursor.execute("PRAGMA foreign_keys=ON")
            finally:
                cursor.close()
    return engine


def iniciar(app):
    app.extensions["motor_mvc"] = motor(app.config["DATABASE_URL"])

    @app.teardown_appcontext
    def cerrar(_error):
        sesion = g.pop("sesion_mvc", None)
        if sesion is not None:
            sesion.close()


def sesion():
    if "sesion_mvc" not in g:
        g.sesion_mvc = Session(current_app.extensions["motor_mvc"])
    return g.sesion_mvc


def revertir():
    if "sesion_mvc" in g:
        g.sesion_mvc.rollback()
