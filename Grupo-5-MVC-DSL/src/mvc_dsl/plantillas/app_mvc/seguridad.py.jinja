from functools import wraps
import os

import click
from flask import Blueprint, abort, flash, redirect, render_template, url_for
from flask_login import LoginManager, current_user, login_user, logout_user, login_required
from flask_wtf import CSRFProtect, FlaskForm
from sqlalchemy import select
from sqlalchemy.exc import IntegrityError, SQLAlchemyError
from werkzeug.security import check_password_hash, generate_password_hash
from wtforms import PasswordField, StringField
from wtforms.validators import DataRequired, Length

from . import db
from .modelos._usuario import Usuario
from .validadores import longitud_utf16

bp = Blueprint("auth", __name__)
login_manager = LoginManager()
csrf = CSRFProtect()


class LoginForm(FlaskForm):
    nombre = StringField("Usuario", validators=[DataRequired(), longitud_utf16(80)])
    contrasena = PasswordField("Contraseña", validators=[DataRequired(), Length(max=256)])


@login_manager.user_loader
def _usuario(usuario_id):
    if not usuario_id.isdecimal() or len(usuario_id) > 10:
        return None
    numero = int(usuario_id)
    if not 1 <= numero <= 2_147_483_647:
        return None
    usuario = db.sesion().get(Usuario, numero)
    return usuario if usuario and usuario.is_active else None


@bp.route("/login", methods=["GET", "POST"])
def login():
    if current_user.is_authenticated:
        return redirect(url_for("inicio"))
    formulario = LoginForm()
    if formulario.validate_on_submit():
        nombre = formulario.nombre.data.strip().lower()
        usuario = db.sesion().scalar(select(Usuario).where(Usuario.nombre == nombre))
        if usuario and usuario.is_active and check_password_hash(usuario.contrasena_hash, formulario.contrasena.data):
            login_user(usuario)
            return redirect(url_for("inicio"))
        flash("Usuario o contraseña incorrectos.", "error")
        return render_template("login.html", formulario=formulario), 401
    return render_template("login.html", formulario=formulario)


@bp.post("/logout")
@login_required
def logout():
    logout_user()
    return redirect(url_for("auth.login"))


def administrador(vista):
    @wraps(vista)
    @login_required
    def protegida(*args, **kwargs):
        if current_user.rol != "administrador":
            abort(403)
        return vista(*args, **kwargs)

    return protegida


def iniciar(app):
    login_manager.login_view = "auth.login"
    login_manager.login_message = None
    # Cargar la sesión solo si una vista o plantilla realmente la usa.
    login_manager.init_app(app, add_context_processor=False)
    app.jinja_env.globals["current_user"] = current_user
    csrf.init_app(app)
    app.register_blueprint(bp)

    @app.cli.command("usuario-crear")
    @click.argument("nombre")
    @click.option("--rol", type=click.Choice(["administrador", "operador"]), required=True)
    def usuario_crear(nombre, rol):
        """Crea una cuenta local de demostración."""
        nombre = nombre.strip().lower()
        if not nombre or len(nombre.encode("utf-16-le")) > 160:
            raise click.ClickException("El nombre de usuario debe ocupar entre 1 y 80 unidades UTF-16.")
        contrasena = os.environ.get("MVC_DEMO_PASSWORD")
        if contrasena is None:
            contrasena = click.prompt("Contraseña", hide_input=True, confirmation_prompt=True)
        if not 10 <= len(contrasena) <= 256 or not contrasena.strip():
            raise click.ClickException("La contraseña debe tener de 10 a 256 caracteres.")
        sesion = db.sesion()
        sesion.add(Usuario(
            nombre=nombre,
            contrasena_hash=generate_password_hash(contrasena),
            rol=rol,
            activo=True,
        ))
        try:
            sesion.commit()
        except IntegrityError:
            sesion.rollback()
            raise click.ClickException("Ese usuario ya existe.") from None
        except SQLAlchemyError as error:
            sesion.rollback()
            app.logger.error("Error al crear usuario: %s", type(error).__name__)
            raise click.ClickException("Revise la conexión y la migración de la base.") from None
        click.echo("Usuario creado.")
