"""Conexiones desechables. El perfil SQL Server se activa explícitamente."""

import os

import pytest


MOTORES = ["sqlite", pytest.param("sqlserver", marks=pytest.mark.sqlserver)]


def _conexion(motor, tmp_path, variable, nombre):
    if motor == "sqlite":
        return f"sqlite:///{(tmp_path / (nombre + '.sqlite')).as_posix()}"

    valor = os.environ.get(variable)
    if not valor:
        pytest.skip(f"SQL Server pendiente: falta {variable}")

    from sqlalchemy import create_engine, text
    from sqlalchemy.engine import make_url
    from sqlalchemy.exc import ArgumentError, SQLAlchemyError

    try:
        url = make_url(valor)
    except ArgumentError:
        pytest.fail(f"{variable} no tiene un formato de URL válido", pytrace=False)
    if url.drivername != "mssql+pyodbc" or url.database != nombre or "odbc_connect" in url.query:
        pytest.fail(f"{variable} debe ser una URL mssql+pyodbc para {nombre}", pytrace=False)

    engine = create_engine(url, hide_parameters=True, connect_args={"timeout": 5})
    try:
        with engine.connect() as connection:
            base, version = connection.execute(
                text("SELECT DB_NAME(), CONVERT(nvarchar(128), SERVERPROPERTY('ProductVersion'))")
            ).one()
            assert base == nombre, "La conexión no apunta a la base desechable esperada"
            tablas = connection.execute(text(
                "SELECT SCHEMA_NAME(schema_id), name FROM sys.tables WHERE is_ms_shipped = 0"
            )).all()
            assert tablas in ([], [("dbo", "alembic_version")]), "La base de pruebas debe estar vacía"
            if tablas:
                assert not connection.scalar(text("SELECT COUNT(*) FROM dbo.alembic_version")), (
                    "La base de pruebas todavía tiene una migración aplicada"
                )
            print(f"SQL Server {version} · base desechable {base}")
    except SQLAlchemyError as error:
        pytest.fail(f"SQL Server no disponible en {nombre} ({type(error).__name__})", pytrace=False)
    finally:
        engine.dispose()
    return valor


@pytest.fixture(params=MOTORES)
def mvc_database_url(request, tmp_path):
    return _conexion(request.param, tmp_path, "TEST_MVC_DATABASE_URL", "mvc_dsl_test_mvc")


@pytest.fixture(params=MOTORES)
def catalogo_database_url(request, tmp_path):
    return _conexion(request.param, tmp_path, "TEST_CATALOGO_DATABASE_URL", "mvc_dsl_test_catalogo")
