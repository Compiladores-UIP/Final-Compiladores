from flask_wtf import FlaskForm
from wtforms import SelectField, StringField
from wtforms.validators import DataRequired, InputRequired, Optional

from .. import validadores as _v


class Formulario(FlaskForm):
    titulo = StringField(
        "Titulo", filters=[_v.texto_o_nulo],
        validators=[
            DataRequired(message="Este campo es obligatorio."),
            _v.longitud_utf16(180),
        ],
    )
    anio = _v.Entero("Anio", validators=[Optional(), _v.rango_entero])
    precio = _v.Importe(
        "Precio", places=None,
        validators=[InputRequired(message="Este campo es obligatorio."), _v.precision_decimal(10, 2)],
    )
    disponible = SelectField(
        "Disponible", choices=_v.OPCIONES_BOOLEANO, coerce=_v.booleano,
        validators=[InputRequired(message="Este campo es obligatorio.")],
        invalid_value_message="Seleccione verdadero o falso.",
    )
    fecha_publicacion = _v.FechaISO("Fecha publicacion", validators=[Optional()])
    autor_id = SelectField(
        "Autor id", coerce=_v.entero_opcion, validators=[InputRequired(message="Este campo es obligatorio.")],
        invalid_value_message="Seleccione un registro existente.",
        invalid_choice_message="Seleccione un registro existente.",
    )
