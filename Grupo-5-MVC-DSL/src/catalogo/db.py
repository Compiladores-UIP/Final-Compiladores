from flask import current_app, g
from sqlalchemy import create_engine, event
from sqlalchemy.engine import Engine
from sqlalchemy.orm import Session


def crear_motor(url) -> Engine:
    motor = create_engine(url, hide_parameters=True, pool_pre_ping=True)
    if motor.dialect.name == "sqlite":
        @event.listens_for(motor, "connect")
        def activar_fks(conexion, _registro):
            cursor = conexion.cursor()
            cursor.execute("PRAGMA foreign_keys = ON")
            cursor.close()

    return motor


def sesion() -> Session:
    if "catalogo_db" not in g:
        g.catalogo_db = Session(current_app.extensions["catalogo_motor"])
    return g.catalogo_db


def cerrar_sesion(_error=None) -> None:
    db = g.pop("catalogo_db", None)
    if db is not None:
        db.close()
