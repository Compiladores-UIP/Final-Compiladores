"""Pruebas del generador y de la aplicación que materializa, sin código de app fijo."""

from contextlib import contextmanager
from decimal import Decimal
import hashlib
import importlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys

from alembic import command
from alembic.config import Config
import pytest
import sqlalchemy as sa

from mvc_dsl import analizar, generador
from mvc_dsl.generador import ErrorGeneracion, generar


ENTRADAS = Path(__file__).resolve().parents[1] / "ejemplos" / "entrada"
CLAVE_PRUEBA = "cuenta-aislada-de-pytest"
SESION_PRUEBA = "cookie-aislada-de-pytest"
CSRF = re.compile(rb'name="csrf_token"[^>]*value="([^"]+)"')


def _generar(nombre, salida):
    fuente = (ENTRADAS / f"{nombre}.mvcdsl").read_text(encoding="utf-8")
    resultado = analizar(fuente)
    assert resultado.correcto, resultado.formatear_diagnosticos()
    return generar(resultado.ir, resultado.fuente, salida)


def test_manifiesto_reproducible_y_esquemas_distintos(tmp_path):
    primera = tmp_path / "primera"
    segunda = tmp_path / "segunda"
    otra = tmp_path / "otra"
    manifiesto = _generar("biblioteca", primera)
    assert _generar("biblioteca", segunda) == manifiesto
    assert (primera / "manifiesto.json").read_bytes() == (segunda / "manifiesto.json").read_bytes()
    assert json.loads((primera / "manifiesto.json").read_text(encoding="utf-8")) == manifiesto
    archivos = manifiesto["archivos"]
    assert {archivo.relative_to(primera).as_posix() for archivo in primera.rglob("*") if archivo.is_file()} == {
        entrada["ruta"] for entrada in archivos
    } | {"manifiesto.json"}
    for entrada in archivos:
        contenido = (primera / entrada["ruta"]).read_bytes()
        assert contenido == (segunda / entrada["ruta"]).read_bytes()
        assert len(contenido) == entrada["tamano"]
        assert hashlib.sha256(contenido).hexdigest() == entrada["sha256"]
    alternativo = _generar("inventario", otra)
    assert alternativo["fuente_sha256"] != manifiesto["fuente_sha256"]
    assert alternativo["ir_sha256"] != manifiesto["ir_sha256"]
    for ruta in [
        "app_mvc/modelos/producto.py", "app_mvc/formularios/producto.py",
        "app_mvc/controladores/producto.py", "app_mvc/templates/producto/detail.html",
    ]:
        assert (otra / ruta).is_file()
        assert not (primera / ruta).exists()
    assert not (otra / "app_mvc/modelos/libro.py").exists()
    revision = (otra / "migrations/versions/0001_inicial.py").read_text(encoding="utf-8")
    assert revision.index('"categoria"') < revision.index('"producto"')
    assert '["categoria.id"]' in revision


def test_fallo_de_escritura_no_publica_carpeta(tmp_path, monkeypatch):
    escribir = Path.write_bytes

    def fallo_controlado(ruta, contenido):
        if ruta.name == "libro.py":
            raise PermissionError("fallo de escritura simulado")
        return escribir(ruta, contenido)

    monkeypatch.setattr(Path, "write_bytes", fallo_controlado)
    with pytest.raises(ErrorGeneracion, match="PermissionError"):
        _generar("biblioteca", tmp_path / "resultado")
    assert list(tmp_path.iterdir()) == []


def _error_windows(codigo):
    error = PermissionError("bloqueo simulado de Windows")
    error.winerror = codigo
    return error


def test_reintenta_publicacion_tras_bloqueo_transitorio_de_windows(tmp_path, monkeypatch):
    fallos = iter((5, 32))
    esperas = []
    intentos = []
    staging = tmp_path / "temporal"
    salida = tmp_path / "resultado"

    def intermitente(ruta, destino):
        intentos.append((ruta, destino))
        codigo = next(fallos, None)
        if codigo is not None:
            raise _error_windows(codigo)

    monkeypatch.setattr(Path, "rename", intermitente)
    monkeypatch.setattr(generador, "sleep", esperas.append)
    generador._publicar(staging, salida)
    assert esperas == [0.05, 0.10]
    assert intentos == [(staging, salida)] * 3


def test_publicacion_revisa_el_destino_al_reintentar(tmp_path, monkeypatch):
    salida = tmp_path / "resultado"
    marca = salida / "archivo_previo.txt"

    def ocupado(_ruta, destino):
        assert not destino.exists()
        destino.mkdir()
        marca.write_text("artefacto ajeno", encoding="utf-8")
        raise _error_windows(5)

    monkeypatch.setattr(Path, "rename", ocupado)
    monkeypatch.setattr(generador, "sleep", lambda _espera: None)
    with pytest.raises(ErrorGeneracion, match="destino ya existe"):
        _generar("biblioteca", salida)
    assert list(tmp_path.iterdir()) == [salida]
    assert list(salida.iterdir()) == [marca]
    assert marca.read_text(encoding="utf-8") == "artefacto ajeno"


@pytest.mark.parametrize(("codigo", "intentos"), [(5, 5), (32, 5), (3, 1)])
def test_publicacion_limita_los_reintentos(tmp_path, monkeypatch, codigo, intentos):
    esperas = []

    def bloqueado(_ruta, _destino):
        raise _error_windows(codigo)

    monkeypatch.setattr(Path, "rename", bloqueado)
    monkeypatch.setattr(generador, "sleep", esperas.append)
    with pytest.raises(ErrorGeneracion, match="PermissionError"):
        _generar("biblioteca", tmp_path / "resultado")
    assert len(esperas) == intentos - 1
    assert list(tmp_path.iterdir()) == []


def _exportar_migracion_sql_server(salida):
    entorno = {
        **os.environ,
        "MVC_MIGRATION_DATABASE_URL": "mssql+pyodbc://@invalid.invalid/demo",
        "PYTHONIOENCODING": "utf-8",
    }
    proceso = subprocess.run(
        [sys.executable, "-m", "alembic", "upgrade", "head", "--sql"],
        cwd=salida, env=entorno, capture_output=True, encoding="utf-8", timeout=30, check=False,
    )
    assert proceso.returncode == 0, proceso.stderr
    return proceso.stdout


def test_exportar_migracion_del_dialecto_sql_server_sin_conectar(tmp_path):
    salida = tmp_path / "biblioteca"
    _generar("biblioteca", salida)
    sql = _exportar_migracion_sql_server(salida)
    assert "IDENTITY" in sql and "nombre NVARCHAR(120) NOT NULL" in sql
    assert "precio NUMERIC(10, 2) NOT NULL" in sql and "disponible BIT NOT NULL" in sql
    assert "fecha_publicacion DATE NULL" in sql
    assert "CONSTRAINT fk_libro_autor_id" in sql and "ON DELETE NO ACTION" in sql


def test_restricciones_sql_server_no_colisionan_entre_si_ni_con_tablas(tmp_path):
    fuente = """PROYECTO restricciones {
        ENTIDAD Padre { id: ENTERO PK AUTO; }
        ENTIDAD Aa {
            id: ENTERO PK AUTO;
            bb_cc: TEXTO(20) REQUERIDO UNICO;
            dd: ENTERO REQUERIDO UNICO;
            bb_cc_fk: ENTERO REQUERIDO FK Padre.id;
        }
        ENTIDAD AaBb {
            id: ENTERO PK AUTO;
            cc: TEXTO(20) REQUERIDO UNICO;
            cc_fk: ENTERO REQUERIDO FK Padre.id;
        }
        ENTIDAD UqAaDd { id: ENTERO PK AUTO; }
        RELACION Padre 1:N Aa POR bb_cc_fk;
        RELACION Padre 1:N AaBb POR cc_fk;
    }"""
    resultado = analizar(fuente)
    assert resultado.correcto, resultado.formatear_diagnosticos()
    salida = tmp_path / "restricciones"
    generar(resultado.ir, resultado.fuente, salida)
    sql = _exportar_migracion_sql_server(salida)
    nombres = re.findall(r"(?:CREATE TABLE|CONSTRAINT) (\w+)", sql)
    assert len(nombres) == len(set(nombres))
    assert {
        "uq_aa_bb_cc", "uq_aa_bb__cc", "uq_aa__dd", "uq_aa_dd",
        "fk_aa_bb_cc_fk", "fk_aa_bb__cc_fk",
    } <= set(nombres)
    modelo = (salida / "app_mvc/modelos/aa_bb.py").read_text(encoding="utf-8")
    assert 'name="uq_aa_bb__cc"' in modelo and 'name="fk_aa_bb__cc_fk"' in modelo


@contextmanager
def _app_generada(nombre, salida, url, monkeypatch):
    _generar(nombre, salida)
    assert not any(modulo == "app_mvc" or modulo.startswith("app_mvc.") for modulo in sys.modules)
    with monkeypatch.context() as configuracion:
        configuracion.syspath_prepend(str(salida))
        configuracion.setenv("MVC_DATABASE_URL", url)
        configuracion.delenv("MVC_MIGRATION_DATABASE_URL", raising=False)
        configuracion.setenv("MVC_SECRET_KEY", SESION_PRUEBA)
        configuracion.setenv("MVC_DEMO_PASSWORD", CLAVE_PRUEBA)
        configuracion.delenv("MVC_COOKIE_SECURE", raising=False)
        alembic = Config(str(salida / "alembic.ini"))
        aplicaciones = []
        try:
            command.upgrade(alembic, "head")
            paquete = importlib.import_module("app_mvc")
            assert Path(paquete.__file__).resolve().is_relative_to(salida.resolve())

            def iniciar():
                app = paquete.create_app({"TESTING": True})
                aplicaciones.append(app)
                return app

            yield iniciar, paquete
        finally:
            for app in aplicaciones:
                app.extensions["motor_mvc"].dispose()
            try:
                command.downgrade(alembic, "base")
            finally:
                for modulo in list(sys.modules):
                    if modulo == "app_mvc" or modulo.startswith("app_mvc."):
                        sys.modules.pop(modulo)


def _alta_usuario(app, usuario, rol):
    resultado = app.test_cli_runner().invoke(args=["usuario-crear", usuario, "--rol", rol])
    assert resultado.exit_code == 0, resultado.output


def _post(cliente, ruta, datos, token_en=None):
    pagina = cliente.get(token_en or ruta)
    token = CSRF.search(pagina.data)
    assert token, f"Sin token CSRF en {token_en or ruta} (HTTP {pagina.status_code})"
    return cliente.post(ruta, data={**datos, "csrf_token": token.group(1).decode("ascii")})


def _login(app, nombre):
    cliente = app.test_client()
    respuesta = _post(cliente, "/login", {"nombre": nombre, "contrasena": CLAVE_PRUEBA})
    assert respuesta.status_code == 302, respuesta.get_data(as_text=True)
    return cliente


def _id(respuesta):
    assert respuesta.status_code == 303, respuesta.get_data(as_text=True)
    return int(respuesta.location.rsplit("/", 1)[1])


def test_mvc_crud_persistencia_integridad_y_seguridad(tmp_path, mvc_database_url, monkeypatch):
    with _app_generada("biblioteca", tmp_path / "app_limpia", mvc_database_url, monkeypatch) as (iniciar, paquete):
        app = iniciar()
        _alta_usuario(app, "demo_admin", "administrador")
        _alta_usuario(app, "demo_operador", "operador")
        anonimo = app.test_client()
        assert anonimo.get("/autor/").location.startswith("/login")
        assert anonimo.post("/login", data={"nombre": "demo_operador"}).status_code == 400
        assert _post(anonimo, "/login", {"nombre": "demo_operador", "contrasena": "incorrecta"}).status_code == 401
        operador = _login(app, "demo_operador")
        assert 'Operador' in operador.get("/").get_data(as_text=True)
        assert b'name="id"' not in operador.get("/autor/nuevo").data
        assert operador.post("/autor/nuevo", data={"nombre": "Sin token"}).status_code == 400

        autor_nuevo = "/autor/nuevo"
        autor = {"nombre": "<b>José & Ana</b>", "correo": "texto libre y único"}
        for nombre_invalido in ("   ", "📚" * 61, "A" * 121):
            assert _post(operador, autor_nuevo, {**autor, "nombre": nombre_invalido}).status_code == 422
        autor_id = _id(_post(operador, autor_nuevo, {**autor, "id": "200"}))
        assert autor_id != 200
        detalle_autor = f"/autor/{autor_id}"
        listado_autores = operador.get("/autor/").get_data(as_text=True)
        assert "&lt;b&gt;José &amp; Ana&lt;/b&gt;" in listado_autores
        assert autor["nombre"] not in listado_autores
        assert "&lt;b&gt;José &amp; Ana&lt;/b&gt;" in operador.get(detalle_autor).get_data(as_text=True)
        assert _post(operador, autor_nuevo, {**autor, "nombre": "Correo duplicado"}).status_code == 409
        autor["nombre"] = "Autora editada"
        assert _id(_post(operador, f"{detalle_autor}/editar", autor)) == autor_id
        assert autor["nombre"] in operador.get(detalle_autor).get_data(as_text=True)
        assert operador.get(f"{detalle_autor}/eliminar").status_code == 403
        assert _post(operador, f"{detalle_autor}/eliminar", {"confirmar": "y"}, detalle_autor).status_code == 403

        libro_nuevo = "/libro/nuevo"
        assert autor["nombre"] in operador.get(libro_nuevo).get_data(as_text=True)
        libro = {
            "titulo": "El compilador", "anio": "0", "precio": "0.00", "disponible": "false",
            "fecha_publicacion": "", "autor_id": str(autor_id),
        }
        for campo, valor in [
            ("autor_id", "9999999"), ("fecha_publicacion", "2025-02-29"),
            ("precio", "0.001"), ("precio", "100000000.00"), ("precio", "NaN"),
            ("anio", "-2147483649"), ("disponible", ""), ("disponible", "quizás"),
        ]:
            rechazo = _post(operador, libro_nuevo, {**libro, campo: valor})
            assert rechazo.status_code == 422, f"{campo}={valor}: HTTP {rechazo.status_code}"
        libro_id = _id(_post(operador, libro_nuevo, libro))
        detalle_libro = f"/libro/{libro_id}"
        for ruta in ("/libro/", detalle_libro):
            contenido = operador.get(ruta).get_data(as_text=True)
            assert libro["titulo"] in contenido and autor["nombre"] in contenido
        libro.update(titulo="Compiladores en acción", fecha_publicacion="2024-02-29")
        assert _id(_post(operador, f"{detalle_libro}/editar", libro)) == libro_id

        app.extensions["motor_mvc"].dispose()
        reiniciada = iniciar()
        administrador = _login(reiniciada, "demo_admin")
        pagina_libro = administrador.get(detalle_libro).get_data(as_text=True)
        assert libro["titulo"] in pagina_libro and "2024-02-29" in pagina_libro
        with reiniciada.app_context():
            modelo = paquete.modelos.POR_NOMBRE["Libro"]
            registro = paquete.db.sesion().get(modelo, libro_id)
            assert (registro.anio, registro.precio, registro.disponible, registro.autor_id) == (
                0, Decimal("0.00"), False, autor_id,
            )
            assert registro.disponible is False
            assert registro.fecha_publicacion.isoformat() == libro["fecha_publicacion"]
            assert paquete.db.sesion().scalar(sa.select(sa.func.count()).select_from(modelo)) == 1
        motor = reiniciada.extensions["motor_mvc"]
        if motor.dialect.name == "mssql":
            with motor.connect() as conexion:
                version = conexion.scalar(sa.text("SELECT version_num FROM alembic_version"))
                fk = conexion.execute(sa.text(
                    "SELECT name, delete_referential_action_desc FROM sys.foreign_keys "
                    "WHERE parent_object_id = OBJECT_ID('libro')"
                )).one()
                relacion = conexion.execute(sa.text(
                    "SELECT a.nombre, l.titulo FROM autor a JOIN libro l ON l.autor_id = a.id"
                )).one()
                assert (version, tuple(fk), tuple(relacion)) == (
                    "0001", ("fk_libro_autor_id", "NO_ACTION"), (autor["nombre"], libro["titulo"]),
                )
                print(f"SQL Server MVC · revisión {version} · {fk.name} {fk.delete_referential_action_desc} · JOIN {tuple(relacion)}")

        eliminar_autor = f"{detalle_autor}/eliminar"
        assert "Confirmo la eliminación" in administrador.get(eliminar_autor).get_data(as_text=True)
        assert _post(administrador, eliminar_autor, {}).status_code == 422
        rechazo = _post(administrador, eliminar_autor, {"confirmar": "y"})
        assert rechazo.status_code == 409 and "tiene dependientes" in rechazo.get_data(as_text=True)
        assert administrador.get(detalle_autor).status_code == 200
        assert administrador.get(detalle_libro).status_code == 200

        with pytest.raises(sa.exc.IntegrityError):
            with motor.begin() as conexion:
                conexion.execute(sa.text("DELETE FROM autor WHERE id = :id"), {"id": autor_id})

        assert _post(administrador, f"{detalle_libro}/eliminar", {"confirmar": "y"}).status_code == 303
        assert administrador.get(detalle_libro).status_code == 404
        assert _post(administrador, eliminar_autor, {"confirmar": "y"}).status_code == 303
        assert administrador.get(detalle_autor).status_code == 404

        def interrumpir_conexion(*_argumentos):
            raise sa.exc.OperationalError("consulta de prueba", {}, RuntimeError("detalle interno de prueba"))

        sa.event.listen(motor, "before_cursor_execute", interrumpir_conexion)
        try:
            fallo = administrador.get("/autor/")
            assert fallo.status_code == 503
            assert b"No se pudo acceder a los datos" in fallo.data
            assert b"detalle interno de prueba" not in fallo.data
        finally:
            sa.event.remove(motor, "before_cursor_execute", interrumpir_conexion)


def test_segundo_dominio_arranca_y_persiste_desde_su_propia_salida(tmp_path, monkeypatch):
    url = f"sqlite:///{(tmp_path / 'inventario.sqlite').as_posix()}"
    with _app_generada("inventario", tmp_path / "inventario", url, monkeypatch) as (iniciar, paquete):
        app = iniciar()
        _alta_usuario(app, "demo_operador", "operador")
        cliente = _login(app, "demo_operador")
        categoria = _id(_post(cliente, "/categoria/nuevo", {"nombre": "Compiladores"}))
        producto = _id(_post(cliente, "/producto/nuevo", {
            "sku": "UI-001", "descripcion": "", "existencias": "-1", "categoria_id": str(categoria),
        }))
        detalle = cliente.get(f"/producto/{producto}").get_data(as_text=True)
        assert all(texto in detalle for texto in ("UI-001", "Compiladores", "Sin valor", "-1"))
        assert cliente.get("/libro/").status_code == 404
        with app.app_context():
            modelo = paquete.modelos.POR_NOMBRE["Producto"]
            assert paquete.db.sesion().get(modelo, producto).descripcion is None
        assert set(sa.inspect(app.extensions["motor_mvc"]).get_table_names()) == {
            "alembic_version", "categoria", "mvc_usuario", "producto",
        }
