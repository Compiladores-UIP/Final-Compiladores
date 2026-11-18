import datetime
import re
from decimal import Decimal

from wtforms import DateField, DecimalField, IntegerField, SelectChoice
from wtforms.validators import ValidationError


_ENTERO = re.compile(r"[+-]?[0-9]+")
_DECIMAL = re.compile(r"[+-]?(?:[0-9]+(?:\.[0-9]+)?|\.[0-9]+)")
_FECHA = re.compile(r"[0-9]{4}-[0-9]{2}-[0-9]{2}")

OPCIONES_BOOLEANO = (
    SelectChoice("", "Sin valor"), SelectChoice("true", "Verdadero"), SelectChoice("false", "Falso"),
)


def entero_opcion(valor):
    if valor is None or valor == "":
        return None
    if type(valor) is int:
        return valor
    if not _ENTERO.fullmatch(valor):
        raise ValueError("Ingrese un entero.")
    return int(valor)


def booleano(valor):
    if valor is None or valor == "":
        return None
    if valor is True or valor == "true":
        return True
    if valor is False or valor == "false":
        return False
    raise ValueError("Seleccione verdadero o falso.")


def texto_o_nulo(valor):
    return valor if valor is not None and valor.strip() else None


def longitud_utf16(maximo):
    def validar(_formulario, campo):
        if campo.data is not None and len(campo.data.encode("utf-16-le")) > 2 * maximo:
            raise ValidationError(f"El texto admite hasta {maximo} unidades UTF-16.")

    return validar


def rango_entero(_formulario, campo):
    if campo.data is not None and not -2_147_483_648 <= campo.data <= 2_147_483_647:
        raise ValidationError("El valor está fuera del rango de SQL INT.")


def precision_decimal(precision, escala):
    def validar(_formulario, campo):
        valor = campo.data
        if valor is None:
            return
        if not valor.is_finite():
            raise ValidationError("Ingrese un número decimal finito.")
        digitos_decimales = max(-valor.as_tuple().exponent, 0)
        digitos_enteros = 0 if valor.is_zero() else max(valor.adjusted() + 1, 0)
        if digitos_decimales > escala or digitos_enteros > precision - escala:
            raise ValidationError(f"Use hasta {precision - escala} dígitos enteros y {escala} decimales.")

    return validar


class Entero(IntegerField):
    def process_formdata(self, valores):
        if valores:
            self.data = None
            self.data = entero_opcion(valores[0])


class Importe(DecimalField):
    def process_formdata(self, valores):
        if valores:
            self.data = None
            if not _DECIMAL.fullmatch(valores[0]):
                raise ValueError("Ingrese un decimal sin separadores de millares.")
            self.data = Decimal(valores[0])


class FechaISO(DateField):
    def process_formdata(self, valores):
        if valores:
            self.data = None
            if not _FECHA.fullmatch(valores[0]):
                raise ValueError("Ingrese una fecha AAAA-MM-DD.")
            try:
                self.data = datetime.date.fromisoformat(valores[0])
            except ValueError:
                raise ValueError("La fecha indicada no existe.") from None
