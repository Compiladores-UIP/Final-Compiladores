from flask import Blueprint
from flask_login import login_required

from .. import crud, modelos
from ..formularios.libro import Formulario
from ..seguridad import administrador

bp = Blueprint("libro", __name__, url_prefix="/libro")
entidad = crud.EntidadMvc(
    nombre="Libro",
    slug="libro",
    modelo=modelos.POR_NOMBRE["Libro"],
    formulario=Formulario,
    campos=(
        "titulo",
        "anio",
        "precio",
        "disponible",
        "fecha_publicacion",
        "autor_id",
    ),
    referencias={
        "autor_id": modelos.POR_NOMBRE["Autor"],
    },
    tiene_dependientes=False,
)


@bp.get("/")
@login_required
def index():
    return crud.listar(entidad)


@bp.route("/nuevo", methods=["GET", "POST"])
@login_required
def create():
    return crud.guardar(entidad)


@bp.get("/<int(min=1,max=2147483647):registro_id>")
@login_required
def detail(registro_id):
    return crud.detalle(entidad, registro_id)


@bp.route("/<int(min=1,max=2147483647):registro_id>/editar", methods=["GET", "POST"])
@login_required
def edit(registro_id):
    return crud.guardar(entidad, registro_id)


@bp.route("/<int(min=1,max=2147483647):registro_id>/eliminar", methods=["GET", "POST"])
@administrador
def delete(registro_id):
    return crud.eliminar(entidad, registro_id)
