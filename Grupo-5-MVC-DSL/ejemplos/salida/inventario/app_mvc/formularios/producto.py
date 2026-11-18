from flask_wtf import FlaskForm
from wtforms import SelectField, StringField
from wtforms.validators import DataRequired, InputRequired, Optional

from .. import validadores as _v


class Formulario(FlaskForm):
    sku = StringField(
        "Sku", filters=[_v.texto_o_nulo],
        validators=[
            DataRequired(message="Este campo es obligatorio."),
            _v.longitud_utf16(32),
        ],
    )
    descripcion = StringField(
        "Descripcion", filters=[_v.texto_o_nulo],
        validators=[
            Optional(),
            _v.longitud_utf16(200),
        ],
    )
    existencias = _v.Entero("Existencias", validators=[InputRequired(message="Este campo es obligatorio."), _v.rango_entero])
    categoria_id = SelectField(
        "Categoria id", coerce=_v.entero_opcion, validators=[InputRequired(message="Este campo es obligatorio.")],
        invalid_value_message="Seleccione un registro existente.",
        invalid_choice_message="Seleccione un registro existente.",
    )
