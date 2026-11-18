import re

from flask_wtf import FlaskForm
from wtforms import IntegerField, PasswordField, StringField, TextAreaField
from wtforms.validators import DataRequired, InputRequired, Length, NumberRange, Regexp, ValidationError
from wtforms.widgets import HiddenInput


PATRON_USUARIO = r"[a-z0-9][a-z0-9_.-]{2,63}"


def normalizar_usuario(nombre: str | None) -> str:
    return (nombre or "").strip().lower()


def usuario_valido(nombre: str) -> bool:
    return re.fullmatch(PATRON_USUARIO, nombre) is not None


def longitud_nombre(_form, campo):
    if len(campo.data.encode("utf-16-le")) // 2 > 120:
        raise ValidationError("El nombre supera el límite de 120 unidades UTF-16.")


class AccesoForm(FlaskForm):
    usuario = StringField("Usuario", filters=[normalizar_usuario], validators=[
        InputRequired(), Regexp(rf"{PATRON_USUARIO}\Z", message="El nombre de usuario no es válido."),
    ])
    password = PasswordField("Contraseña", validators=[InputRequired(), Length(max=256)])


class ProyectoForm(FlaskForm):
    nombre = StringField("Nombre visible", filters=[lambda valor: valor.strip() if valor else ""], validators=[
        DataRequired(message="Escribe un nombre."), longitud_nombre,
    ])
    fuente = TextAreaField("Fuente MVC-DSL", validators=[
        DataRequired(message="Escribe la definición DSL."),
        Length(max=100_000, message="La fuente excede los 100 000 caracteres."),
    ])


class EdicionForm(ProyectoForm):
    version = IntegerField(widget=HiddenInput(), validators=[InputRequired(), NumberRange(min=1)])


class AccionForm(FlaskForm):
    pass
