import os
from pathlib import Path

import click
from flask import Flask, current_app, render_template
from flask.cli import with_appcontext
from flask_login import LoginManager, current_user
from flask_wtf import CSRFProtect
from flask_wtf.csrf import CSRFError
from sqlalchemy.exc import IntegrityError, SQLAlchemyError
from werkzeug.exceptions import HTTPException
from werkzeug.security import generate_password_hash

from .controladores import web
from .db import cerrar_sesion, crear_motor, sesion
from .formularios import normalizar_usuario, usuario_valido
from .modelos import Usuario


def create_app(config: dict | None = None) -> Flask:
    app = Flask(__name__)
    app.config.from_mapping(
        DATABASE_URL=os.environ.get("CATALOGO_DATABASE_URL"),
        SECRET_KEY=os.environ.get("CATALOGO_SECRET_KEY"),
        ARTIFACT_ROOT=os.environ.get("CATALOGO_ARTIFACT_ROOT", str(Path.cwd() / "build" / "catalogo")),
        SESSION_COOKIE_NAME="catalogo_session",
        SESSION_COOKIE_HTTPONLY=True,
        SESSION_COOKIE_SAMESITE="Lax",
        SESSION_COOKIE_SECURE=os.environ.get("CATALOGO_COOKIE_SECURE") == "1",
        MAX_CONTENT_LENGTH=2_000_000,
        MAX_FORM_MEMORY_SIZE=2_000_000,
    )
    if config is not None:
        app.config.update(config)
    if not app.config["DATABASE_URL"] or not app.config["SECRET_KEY"]:
        raise RuntimeError("Configura CATALOGO_DATABASE_URL y CATALOGO_SECRET_KEY antes de iniciar el catálogo.")
    app.extensions["catalogo_motor"] = crear_motor(app.config["DATABASE_URL"])
    app.teardown_appcontext(cerrar_sesion)
    CSRFProtect(app)
    login = LoginManager()
    login.init_app(app, add_context_processor=False)
    app.jinja_env.globals["current_user"] = current_user
    login.login_view = "web.login"
    login.login_message = "Inicia sesión para continuar."

    @login.user_loader
    def cargar_usuario(id):
        if not id.isascii() or not id.isdecimal() or len(id) > 10:
            return None
        usuario = sesion().get(Usuario, int(id)) if 0 < int(id) <= 2_147_483_647 else None
        return usuario if usuario is not None and usuario.activo else None

    app.register_blueprint(web)
    app.cli.add_command(crear_usuario)

    @app.after_request
    def proteger_respuesta(response):
        response.headers["Cache-Control"] = "no-store"
        response.headers["X-Content-Type-Options"] = "nosniff"
        response.headers["X-Frame-Options"] = "DENY"
        response.headers["Referrer-Policy"] = "same-origin"
        response.headers["Content-Security-Policy"] = (
            "default-src 'self'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'"
        )
        return response

    @app.errorhandler(CSRFError)
    def csrf_invalido(_error):
        return render_template("error.html", codigo=400,
                               mensaje="El formulario venció o el token de seguridad es inválido. Vuelve a abrirlo."), 400

    @app.errorhandler(HTTPException)
    def error_http(error):
        mensajes = {400: "La solicitud no es válida.", 403: "Tu rol no autoriza esta acción.",
                    404: "El recurso solicitado no está disponible.", 409: error.description,
                    413: "La solicitud supera el tamaño permitido."}
        if error.code not in mensajes:
            return error
        return render_template("error.html", codigo=error.code, mensaje=mensajes[error.code]), error.code

    @app.errorhandler(IntegrityError)
    def error_integridad(error):
        cerrar_sesion()
        app.logger.warning("Integridad del catálogo: %s", type(error).__name__)
        return render_template("error.html", codigo=409,
                               mensaje="El cambio entra en conflicto con los datos existentes."), 409

    @app.errorhandler(SQLAlchemyError)
    def error_bd(error):
        cerrar_sesion()
        app.logger.error("Persistencia del catálogo: %s", type(error).__name__)
        return render_template("error.html", codigo=503,
                               mensaje="La base del catálogo no está disponible o requiere su migración."), 503

    @app.errorhandler(Exception)
    def error_interno(error):
        cerrar_sesion()
        app.logger.error("Catálogo: %s", type(error).__name__)
        return render_template("error.html", codigo=500, mensaje="No fue posible completar la solicitud."), 500

    return app


@click.command("crear-usuario")
@click.option("--usuario", required=True)
@click.option("--rol", type=click.Choice(["Administrador", "Operador"]), required=True)
@with_appcontext
def crear_usuario(usuario: str, rol: str) -> None:
    """Crea una cuenta local del catálogo."""
    nombre = normalizar_usuario(usuario)
    if not usuario_valido(nombre):
        raise click.ClickException("Usa de 3 a 64 caracteres ASCII: letras, números, punto, guion o guion bajo.")
    password = os.environ.get("CATALOGO_USER_PASSWORD")
    if not password:
        password = click.prompt("Contraseña", hide_input=True, confirmation_prompt=True)
    if not 12 <= len(password) <= 256 or not password.strip():
        raise click.ClickException("La contraseña debe tener de 12 a 256 caracteres.")
    db = sesion()
    try:
        db.add(Usuario(usuario=nombre, rol=rol, password_hash=generate_password_hash(password)))
        db.commit()
    except IntegrityError:
        db.rollback()
        raise click.ClickException("El nombre de usuario ya está registrado.") from None
    except SQLAlchemyError as error:
        db.rollback()
        current_app.logger.error("Alta de usuario: %s", type(error).__name__)
        raise click.ClickException("Revisa la conexión y la migración de la base del catálogo.") from None
    click.echo("Usuario del catálogo creado.")
