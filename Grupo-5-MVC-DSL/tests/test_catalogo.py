import hashlib
import json
import re
import secrets
from pathlib import Path

import pytest
import sqlalchemy as sa
from alembic import command
from alembic.config import Config
from sqlalchemy.exc import SQLAlchemyError
from sqlalchemy.orm import Session
from werkzeug.security import check_password_hash

from catalogo import create_app
from catalogo import servicios
from catalogo.modelos import Artefacto, Compilacion, Diagnostico, FuenteVersion, Usuario


RAIZ = Path(__file__).resolve().parents[1]
ENTRADAS = RAIZ / "ejemplos" / "entrada"
VALIDO = (ENTRADAS / "biblioteca.mvcdsl").read_text(encoding="utf-8")
INVALIDO = (ENTRADAS / "invalido_lexico.mvcdsl").read_text(encoding="utf-8")


@pytest.fixture
def catalogo(catalogo_database_url, tmp_path, monkeypatch):
    migracion = Config(str(RAIZ / "alembic_catalogo.ini"))
    migracion.attributes["database_url"] = catalogo_database_url
    command.upgrade(migracion, "head")
    app = create_app({"TESTING": True, "DATABASE_URL": catalogo_database_url,
                      "SECRET_KEY": secrets.token_hex(32), "ARTIFACT_ROOT": tmp_path / "publicadas"})
    password = secrets.token_urlsafe(18)
    monkeypatch.setenv("CATALOGO_USER_PASSWORD", password)
    runner = app.test_cli_runner()
    try:
        for usuario, rol in (("admin_demo", "Administrador"), ("operador_demo", "Operador")):
            resultado = runner.invoke(args=["crear-usuario", "--usuario", usuario, "--rol", rol])
            assert resultado.exit_code == 0, resultado.output
        monkeypatch.delenv("CATALOGO_USER_PASSWORD")
        yield app, password
    finally:
        app.extensions["catalogo_motor"].dispose()
        command.downgrade(migracion, "base")


def csrf(respuesta):
    assert respuesta.status_code == 200
    encontrado = re.search(r'name="csrf_token"[^>]*value="([^"]+)"', respuesta.get_data(as_text=True))
    assert encontrado is not None, "El formulario debe tener token CSRF"
    return encontrado.group(1)


def enviar(cliente, pagina, destino=None, **datos):
    token = csrf(cliente.get(pagina))
    return cliente.post(destino or pagina, data={"csrf_token": token, **datos})


def autenticar(app, password, usuario="admin_demo"):
    cliente = app.test_client()
    respuesta = enviar(cliente, "/login", usuario=usuario, password=password)
    assert respuesta.status_code == 302
    return cliente


def nueva_definicion(cliente, texto=VALIDO, nombre="Biblioteca de prueba"):
    alta = enviar(cliente, "/proyectos/nuevo", nombre=nombre, fuente=texto)
    assert alta.status_code == 302
    return alta.location


def versiones(detalle):
    return [int(v) for v in re.findall(r'href="/fuentes/(\d+)"', detalle.get_data(as_text=True))]


def compilar(cliente, detalle, fuente_id):
    respuesta = enviar(cliente, detalle, f"/fuentes/{fuente_id}/compilar")
    assert respuesta.status_code == 302
    return respuesta.location


def test_catalogo_versiona_compila_y_preserva_historial(catalogo):
    app, password = catalogo
    cliente = autenticar(app, password)
    fuente_original = VALIDO + "// <script>alert(1)</script>\n"
    detalle = nueva_definicion(cliente, fuente_original.replace("\n", "\r\n"), "Biblioteca <b>UIP</b>")
    listado = cliente.get("/proyectos").get_data(as_text=True)
    assert "Biblioteca &lt;b&gt;UIP&lt;/b&gt;" in listado
    fuente_1, = versiones(cliente.get(detalle))
    edicion = enviar(cliente, f"{detalle}/editar", nombre="Biblioteca actualizada", fuente=INVALIDO, version=1)
    assert edicion.status_code == 302
    fuente_2, anterior = versiones(cliente.get(detalle))
    assert anterior == fuente_1
    viejo = cliente.get(f"/fuentes/{fuente_1}").get_data(as_text=True)
    assert "&lt;script&gt;alert(1)&lt;/script&gt;" in viejo and "<script>" not in viejo
    assert hashlib.sha256(fuente_original.encode("utf-8")).hexdigest() in viejo
    obsoleto = enviar(cliente, f"{detalle}/editar", nombre="Obsoleto", fuente=VALIDO, version=1)
    assert obsoleto.status_code == 409

    exito = compilar(cliente, detalle, fuente_1)
    error = compilar(cliente, detalle, fuente_2)
    vista_exito = cliente.get(exito).get_data(as_text=True)
    vista_error = cliente.get(error).get_data(as_text=True)
    assert all(valor in vista_exito for valor in ("Tokens", "Árbol sintáctico", "Tabla de símbolos",
                                                  "Representación intermedia", "app_mvc/modelos/libro.py"))
    assert "LEX_CARACTER" in vista_error and "columna" in vista_error and "Artefactos" not in vista_error
    assert cliente.get(f"{detalle}/eliminar").status_code == 409
    assert enviar(cliente, detalle, f"{detalle}/eliminar").status_code == 409
    assert cliente.get(detalle).status_code == 200

    artefacto = re.search(r'href="(/compilaciones/\d+/artefactos/\d+)">manifiesto\.json', vista_exito).group(1)
    descarga = cliente.get(artefacto)
    assert descarga.status_code == 200
    assert descarga.headers["Content-Disposition"].startswith("attachment;")
    assert descarga.headers["Cache-Control"] == "no-store"
    manifiesto = json.loads(descarga.data)
    assert manifiesto["fuente_sha256"] == hashlib.sha256(fuente_original.encode("utf-8")).hexdigest()
    assert cliente.get(f"{error}/artefactos/{artefacto.rsplit('/', 1)[-1]}").status_code == 404
    assert cliente.get(f"{exito}/artefactos/..%2F..%2F.env").status_code == 404

    with Session(app.extensions["catalogo_motor"]) as db:
        exito_db = db.get(Compilacion, int(exito.rsplit("/", 1)[-1]))
        error_db = db.get(Compilacion, int(error.rsplit("/", 1)[-1]))
        assert (exito_db.fuente_id, exito_db.estado) == (fuente_1, "exito")
        assert (error_db.fuente_id, error_db.estado) == (fuente_2, "error")
        assert db.get(FuenteVersion, fuente_1).texto == fuente_original
        assert db.scalar(sa.select(Diagnostico.codigo).where(Diagnostico.compilacion_id == error_db.id)) == "LEX_CARACTER"
        assert db.scalar(sa.select(Artefacto.id).where(Artefacto.compilacion_id == error_db.id)) is None
        path = app.config["ARTIFACT_ROOT"] / exito_db.carpeta / "manifiesto.json"
    path.write_text("manifiesto alterado", encoding="utf-8")
    assert cliente.get(artefacto).status_code == 404


def test_catalogo_roles_csrf_y_borrado_confirmado(catalogo):
    app, password = catalogo
    anonimo = app.test_client()
    assert anonimo.get("/proyectos").status_code == 302
    assert anonimo.get("/proyectos/1").status_code == 302
    assert anonimo.get("/compilaciones/1/artefactos/1").status_code == 302
    assert anonimo.post("/login", data={"usuario": "admin_demo", "password": password}).status_code == 400

    operador = autenticar(app, password, "operador_demo")
    assert operador.post("/proyectos/nuevo", data={"nombre": "Sin CSRF", "fuente": VALIDO}).status_code == 400
    assert enviar(operador, "/proyectos/nuevo", nombre="  ", fuente=VALIDO).status_code == 422
    detalle = nueva_definicion(operador)
    assert "Eliminar borrador" not in operador.get(detalle).get_data(as_text=True)
    assert operador.get(f"{detalle}/eliminar").status_code == 403
    assert enviar(operador, detalle, f"{detalle}/eliminar").status_code == 403
    assert enviar(operador, f"{detalle}/editar", nombre="Borrador editado", fuente=INVALIDO, version=1).status_code == 302

    admin = autenticar(app, password)
    confirmacion = admin.get(f"{detalle}/eliminar")
    assert "Confirmar eliminación" in confirmacion.get_data(as_text=True)
    assert admin.get(detalle).status_code == 200
    assert admin.post(f"{detalle}/eliminar").status_code == 400
    assert enviar(admin, f"{detalle}/eliminar").status_code == 302
    assert admin.get(detalle).status_code == 404
    assert admin.get("/logout").status_code == 405
    assert enviar(admin, "/proyectos", "/logout").status_code == 302
    assert admin.get("/proyectos").status_code == 302

    with Session(app.extensions["catalogo_motor"]) as db:
        guardado = db.scalar(sa.select(Usuario.password_hash).where(Usuario.usuario == "admin_demo"))
        assert guardado != password and check_password_hash(guardado, password)
        assert db.scalar(sa.select(sa.func.count()).select_from(FuenteVersion)) == 0


def test_catalogo_revierte_registro_y_retira_archivos_ante_fallo(catalogo, monkeypatch):
    app, password = catalogo
    operador = autenticar(app, password, "operador_demo")
    detalle = nueva_definicion(operador)
    fuente_id, = versiones(operador.get(detalle))
    registrar = servicios._registrar_artefactos

    def falla_registro(db, compilacion_id, carpeta, manifiesto):
        registrar(db, compilacion_id, carpeta, manifiesto)
        db.flush()
        raise SQLAlchemyError("Fallo de registro provocado por la prueba")

    monkeypatch.setattr(servicios, "_registrar_artefactos", falla_registro)
    error = compilar(operador, detalle, fuente_id)
    vista = operador.get(error).get_data(as_text=True)
    assert "INF_REGISTRO" in vista and "Artefactos" not in vista
    assert not list(app.config["ARTIFACT_ROOT"].iterdir())
    with Session(app.extensions["catalogo_motor"]) as db:
        assert db.scalar(sa.select(sa.func.count()).select_from(Artefacto)) == 0
        assert db.scalar(sa.select(Compilacion.estado)) == "error"


def test_catalogo_responde_sin_traza_si_falla_la_bd(tmp_path):
    inexistente = (tmp_path / "directorio-ausente" / "bd.sqlite").as_posix()
    app = create_app({"TESTING": True, "DATABASE_URL": f"sqlite:///{inexistente}",
                      "SECRET_KEY": secrets.token_hex(32)})
    cliente = app.test_client()
    try:
        with cliente.session_transaction() as sesion_web:
            sesion_web["_user_id"] = "1"
        respuesta = cliente.get("/proyectos")
        assert respuesta.status_code == 503
        html = respuesta.get_data(as_text=True)
        assert "requiere su migración" in html and "OperationalError" not in html
    finally:
        app.extensions["catalogo_motor"].dispose()
