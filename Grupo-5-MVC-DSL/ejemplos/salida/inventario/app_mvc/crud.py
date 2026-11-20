from dataclasses import dataclass

from flask import abort, current_app, flash, redirect, render_template, request, url_for
from flask_wtf import FlaskForm
from sqlalchemy import select
from sqlalchemy.exc import IntegrityError
from sqlalchemy.orm import selectinload
from wtforms import BooleanField, SelectChoice
from wtforms.validators import DataRequired

from . import db


@dataclass(frozen=True)
class EntidadMvc:
    nombre: str
    slug: str
    modelo: type
    formulario: type[FlaskForm]
    campos: tuple[str, ...]
    referencias: dict[str, type]
    tiene_dependientes: bool

    def valor(self, registro, campo):
        if campo in self.referencias:
            relacionado = getattr(registro, f"_rel_{campo}")
            return relacionado._etiqueta
        valor = getattr(registro, campo)
        if isinstance(valor, bool):
            return "Sí" if valor else "No"
        return valor if valor is not None else "Sin valor"


class ConfirmarEliminacion(FlaskForm):
    confirmar = BooleanField(
        "Confirmo la eliminación", validators=[DataRequired(message="Confirme la eliminación.")],
    )


def _mostrar(accion, entidad, **datos):
    return render_template(f"{entidad.slug}/{accion}.html", entidad=entidad, **datos)


def _redirigir(accion, entidad, **datos):
    return redirect(url_for(f"{entidad.slug}.{accion}", **datos), code=303)


def _buscar(entidad, registro_id):
    registro = db.sesion().get(entidad.modelo, registro_id)
    if registro is None:
        abort(404)
    return registro


def _formulario(entidad, registro=None):
    formulario = entidad.formulario(obj=registro)
    for nombre, modelo in entidad.referencias.items():
        opciones = db.sesion().scalars(select(modelo).order_by(modelo.id))
        getattr(formulario, nombre).choices = [
            SelectChoice("", "Seleccione un registro"),
            *(SelectChoice(str(objeto.id), objeto._etiqueta) for objeto in opciones),
        ]
    return formulario


def _confirmar(sesion, mensaje_conflicto):
    try:
        sesion.commit()
    except IntegrityError:
        sesion.rollback()
        current_app.logger.info("Restricción de integridad MVC.")
        flash(mensaje_conflicto, "error")
        return False
    return True


def listar(entidad):
    consulta = select(entidad.modelo).order_by(entidad.modelo.id)
    for campo in entidad.referencias:
        consulta = consulta.options(selectinload(getattr(entidad.modelo, f"_rel_{campo}")))
    registros = db.sesion().scalars(consulta).all()
    return _mostrar("index", entidad, registros=registros)


def detalle(entidad, registro_id):
    return _mostrar("detail", entidad, registro=_buscar(entidad, registro_id))


def guardar(entidad, registro_id=None):
    es_nuevo = registro_id is None
    accion = "create" if es_nuevo else "edit"
    registro = entidad.modelo() if es_nuevo else _buscar(entidad, registro_id)
    formulario = _formulario(entidad, registro)
    if formulario.validate_on_submit():
        for campo in entidad.campos:
            setattr(registro, campo, getattr(formulario, campo).data)
        sesion = db.sesion()
        sesion.add(registro)
        conflicto = "Revise los campos únicos o seleccione una referencia que siga disponible."
        if _confirmar(sesion, conflicto):
            flash("Registro guardado.", "exito")
            return _redirigir("detail", entidad, registro_id=registro.id)
        return _mostrar(accion, entidad, formulario=formulario, registro=registro), 409
    estado = 422 if request.method == "POST" else 200
    return _mostrar(accion, entidad, formulario=formulario, registro=registro), estado


def eliminar(entidad, registro_id):
    registro = _buscar(entidad, registro_id)
    formulario = ConfirmarEliminacion()
    if formulario.validate_on_submit():
        sesion = db.sesion()
        sesion.delete(registro)
        conflicto = "Otro registro impide la eliminación."
        if entidad.tiene_dependientes:
            conflicto = "El registro tiene dependientes. Elimine o reasigne primero los registros relacionados."
        if _confirmar(sesion, conflicto):
            flash("Registro eliminado.", "exito")
            return _redirigir("index", entidad)
        return _mostrar("delete", entidad, formulario=formulario, registro=registro), 409
    estado = 422 if request.method == "POST" else 200
    return _mostrar("delete", entidad, formulario=formulario, registro=registro), estado
