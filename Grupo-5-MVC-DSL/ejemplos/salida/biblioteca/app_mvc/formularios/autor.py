from flask_wtf import FlaskForm
from wtforms import SelectField, StringField
from wtforms.validators import DataRequired, InputRequired, Optional

from .. import validadores as _v


class Formulario(FlaskForm):
    nombre = StringField(
        "Nombre", filters=[_v.texto_o_nulo],
        validators=[
            DataRequired(message="Este campo es obligatorio."),
            _v.longitud_utf16(120),
        ],
    )
    correo = StringField(
        "Correo", filters=[_v.texto_o_nulo],
        validators=[
            DataRequired(message="Este campo es obligatorio."),
            _v.longitud_utf16(160),
        ],
    )
