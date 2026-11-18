import os

from flask import Flask, current_app, render_template
from flask_login import login_required
from flask_wtf.csrf import CSRFError
from sqlalchemy.exc import SQLAlchemyError

from . import db, seguridad
from .controladores import producto as _controlador_1
from .controladores import categoria as _controlador_2


def create_app(config=None):
    app = Flask(__name__)
    app.config.from_mapping(
        SECRET_KEY=os.environ.get("MVC_SECRET_KEY"),
        DATABASE_URL=os.environ.get("MVC_DATABASE_URL"),
        SESSION_COOKIE_NAME="mvcdsl_inventario",
        SESSION_COOKIE_HTTPONLY=True,
        SESSION_COOKIE_SAMESITE="Lax",
        SESSION_COOKIE_SECURE=os.environ.get("MVC_COOKIE_SECURE") == "1",
        MAX_CONTENT_LENGTH=128 * 1024,
        DEBUG=False,
    )
    if config:
        app.config.update(config)
    for clave in ("SECRET_KEY", "DATABASE_URL"):
        if not app.config[clave]:
            raise RuntimeError(f"Configure MVC_{clave} para iniciar la aplicación.")
    db.iniciar(app)
    seguridad.iniciar(app)
    app.register_blueprint(_controlador_1.bp)
    app.register_blueprint(_controlador_2.bp)

    @app.get("/")
    @login_required
    def inicio():
        return render_template("inicio.html")

    @app.errorhandler(CSRFError)
    def csrf_invalido(_error):
        return render_template("error.html", mensaje="Formulario vencido o sin comprobación CSRF."), 400

    @app.errorhandler(403)
    def prohibido(_error):
        return render_template("error.html", mensaje="Su rol no permite esta acción."), 403

    @app.errorhandler(404)
    def no_encontrado(_error):
        return render_template("error.html", mensaje="El recurso solicitado no existe."), 404

    @app.errorhandler(413)
    def solicitud_grande(_error):
        return render_template("error.html", mensaje="El formulario supera el tamaño permitido."), 413

    @app.errorhandler(SQLAlchemyError)
    def error_bd(error):
        db.revertir()
        current_app.logger.error("Error de persistencia: %s", type(error).__name__)
        mensaje = "No se pudo acceder a los datos. Revise la conexión y la migración."
        return render_template("error.html", mensaje=mensaje, sin_sesion=True), 503

    return app
