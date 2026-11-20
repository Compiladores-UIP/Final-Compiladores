import hashlib
import io
import json
from pathlib import PurePosixPath

import sqlalchemy as sa
from flask import Blueprint, abort, current_app, flash, redirect, render_template, request, send_file, session, url_for
from flask_login import current_user, login_required, login_user, logout_user
from werkzeug.security import check_password_hash

from .db import sesion
from .formularios import AccesoForm, AccionForm, EdicionForm, ProyectoForm
from .modelos import Artefacto, Compilacion, Diagnostico, FuenteVersion, Proyecto, Usuario
from .servicios import (
    ConflictoProyecto, carpeta_compilacion, compilar_fuente, crear_proyecto,
    editar_proyecto, eliminar_borrador, leer_artefacto,
)


web = Blueprint("web", __name__)


def buscar(modelo, id):
    registro = sesion().get(modelo, id) if 0 < id <= 2_147_483_647 else None
    if registro is None:
        abort(404)
    return registro


@web.get("/")
def inicio():
    return redirect(url_for("web.proyectos"))


@web.route("/login", methods=["GET", "POST"])
def login():
    if current_user.is_authenticated:
        return redirect(url_for("web.proyectos"))
    form = AccesoForm()
    if form.validate_on_submit():
        usuario = sesion().scalar(sa.select(Usuario).where(Usuario.usuario == form.usuario.data))
        if usuario is not None and usuario.activo and check_password_hash(usuario.password_hash, form.password.data):
            session.clear()
            login_user(usuario)
            return redirect(url_for("web.proyectos"))
        return render_template("login.html", form=form, mensaje="Usuario o contraseña incorrectos."), 401
    return render_template("login.html", form=form), 422 if request.method == "POST" else 200


@web.post("/logout")
@login_required
def logout():
    logout_user()
    session.clear()
    return redirect(url_for("web.login"))


@web.get("/proyectos")
@login_required
def proyectos():
    registros = sesion().scalars(sa.select(Proyecto).order_by(Proyecto.actualizado.desc(), Proyecto.id.desc()))
    return render_template("proyectos.html", proyectos=registros)


@web.route("/proyectos/nuevo", methods=["GET", "POST"])
@login_required
def nuevo():
    form = ProyectoForm()
    if form.validate_on_submit():
        id = crear_proyecto(sesion(), form.nombre.data, form.fuente.data)
        flash("Definición guardada como versión 1.")
        return redirect(url_for("web.proyecto", id=id))
    return render_template("proyecto_form.html", form=form, titulo="Nueva definición"), 422 if request.method == "POST" else 200


@web.get("/proyectos/<int:id>")
@login_required
def proyecto(id):
    registro = buscar(Proyecto, id)
    versiones = sesion().scalars(sa.select(FuenteVersion).where(FuenteVersion.proyecto_id == id)
                                .order_by(FuenteVersion.numero.desc())).all()
    compilaciones = sesion().execute(sa.select(Compilacion, FuenteVersion.numero)
                                     .join(FuenteVersion, Compilacion.fuente_id == FuenteVersion.id)
                                     .where(FuenteVersion.proyecto_id == id).order_by(Compilacion.id.desc()))
    return render_template("proyecto.html", proyecto=registro, versiones=versiones, compilaciones=compilaciones)


@web.route("/proyectos/<int:id>/editar", methods=["GET", "POST"])
@login_required
def editar(id):
    registro = buscar(Proyecto, id)
    ultima = sesion().scalar(sa.select(FuenteVersion).where(FuenteVersion.proyecto_id == id,
                                                           FuenteVersion.numero == registro.version_actual))
    form = EdicionForm(data={"nombre": registro.nombre, "fuente": ultima.texto, "version": registro.version_actual})
    if form.validate_on_submit():
        try:
            editar_proyecto(sesion(), id, form.version.data, form.nombre.data, form.fuente.data)
        except ConflictoProyecto as error:
            abort(409, description=str(error))
        flash("Se conservó la fuente anterior y se guardó una versión nueva.")
        return redirect(url_for("web.proyecto", id=id))
    return render_template("proyecto_form.html", form=form, titulo="Editar definición", proyecto=registro), 422 if request.method == "POST" else 200


@web.route("/proyectos/<int:id>/eliminar", methods=["GET", "POST"])
@login_required
def eliminar(id):
    if current_user.rol != "Administrador":
        abort(403)
    registro = buscar(Proyecto, id)
    if registro.estado != "borrador":
        abort(409, description="La definición tiene historial de compilación y se conserva.")
    form = AccionForm()
    if form.validate_on_submit():
        try:
            eliminar_borrador(sesion(), id)
        except ConflictoProyecto as error:
            abort(409, description=str(error))
        flash("Borrador eliminado.")
        return redirect(url_for("web.proyectos"))
    return render_template("proyecto_eliminar.html", form=form, proyecto=registro), 422 if request.method == "POST" else 200


@web.get("/fuentes/<int:id>")
@login_required
def fuente(id):
    version = buscar(FuenteVersion, id)
    return render_template("fuente.html", version=version, proyecto=buscar(Proyecto, version.proyecto_id),
                           accion=AccionForm())


@web.post("/fuentes/<int:id>/compilar")
@login_required
def compilar(id):
    if not AccionForm().validate_on_submit():
        abort(400)
    try:
        compilacion_id = compilar_fuente(sesion(), buscar(FuenteVersion, id))
    except ConflictoProyecto as error:
        abort(409, description=str(error))
    return redirect(url_for("web.compilacion", id=compilacion_id))


@web.get("/compilaciones/<int:id>")
@login_required
def compilacion(id):
    registro = buscar(Compilacion, id)
    version = buscar(FuenteVersion, registro.fuente_id)
    diagnosticos = sesion().scalars(sa.select(Diagnostico).where(Diagnostico.compilacion_id == id)
                                    .order_by(Diagnostico.id))
    artefactos = []
    if registro.estado == "exito":
        artefactos = sesion().scalars(sa.select(Artefacto).where(Artefacto.compilacion_id == id)
                                      .order_by(Artefacto.ruta))
    inspeccion = json.loads(registro.inspeccion_json) if registro.inspeccion_json is not None else {}
    secciones = [(titulo, json.dumps(inspeccion[clave], ensure_ascii=False, indent=2))
                 for clave, titulo in (("tokens", "Tokens"), ("ast", "Árbol sintáctico"),
                                       ("simbolos", "Tabla de símbolos"), ("ir", "Representación intermedia"))
                 if inspeccion.get(clave) is not None]
    return render_template("compilacion.html", compilacion=registro, version=version,
                           diagnosticos=diagnosticos, artefactos=artefactos, secciones=secciones)


@web.get("/compilaciones/<int:id>/artefactos/<int:artifact_id>")
@login_required
def descargar(id, artifact_id):
    registro = buscar(Compilacion, id)
    artefacto = buscar(Artefacto, artifact_id)
    if registro.estado != "exito" or artefacto.compilacion_id != id:
        abort(404)
    try:
        datos = leer_artefacto(carpeta_compilacion(registro.carpeta), artefacto.ruta, artefacto.tamano)
        if hashlib.sha256(datos).hexdigest() != artefacto.sha256:
            raise ValueError("Huella de artefacto incoherente.")
    except (OSError, ValueError) as error:
        current_app.logger.warning("Artefacto %s inaccesible: %s", artefacto.id, type(error).__name__)
        abort(404)
    return send_file(io.BytesIO(datos), as_attachment=True, download_name=PurePosixPath(artefacto.ruta).name,
                     mimetype="application/octet-stream")
