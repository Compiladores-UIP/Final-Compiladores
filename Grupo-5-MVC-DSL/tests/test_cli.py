import json
import os
import subprocess
import sys
from pathlib import Path

import pytest


ENTRADAS = Path(__file__).resolve().parents[1] / "ejemplos" / "entrada"


def ejecutar(*args):
    return subprocess.run(
        [sys.executable, "-m", "mvc_dsl", *map(str, args)],
        capture_output=True,
        encoding="utf-8",
        env={**os.environ, "PYTHONIOENCODING": "utf-8"},
        check=False,
    )


@pytest.mark.parametrize(
    ("entrada", "estado", "codigo", "ast"),
    [
        ("biblioteca", 0, None, True),
        ("invalido_lexico", 1, "LEX_CARACTER", False),
        ("invalido_sintactico", 1, "SIN_ESPERADO", False),
        ("invalido_semantico", 1, "SEM_TIPO", True),
    ],
)
def test_inspeccion_json_muestra_las_fases_alcanzadas(entrada, estado, codigo, ast):
    archivo = ENTRADAS / f"{entrada}.mvcdsl"
    proceso = ejecutar("inspeccionar", archivo, "--json")
    assert proceso.returncode == estado, proceso.stderr
    assert proceso.stderr == ""
    resultado = json.loads(proceso.stdout)
    assert resultado["fuente"].strip() == archivo.read_text(encoding="utf-8").strip()
    assert resultado["tokens"]
    assert (resultado["ast"] is not None) == ast
    assert (resultado["ir"] is not None) == (estado == 0)
    if codigo:
        assert codigo in {item["codigo"] for item in resultado["diagnosticos"]}


def test_destino_nuevo_y_compilacion_invalida_no_modifican_salida(tmp_path):
    salida = tmp_path / "app"
    invalido = ENTRADAS / "invalido_semantico.mvcdsl"
    valido = ENTRADAS / "biblioteca.mvcdsl"
    proceso = ejecutar("compilar", invalido, "--output", salida)
    assert proceso.returncode == 1
    assert "SEM_TIPO" in proceso.stderr and "^" in proceso.stderr
    assert not salida.exists()
    proceso = ejecutar("compilar", valido, "--output", salida)
    assert proceso.returncode == 0, proceso.stderr
    manifiesto = salida / "manifiesto.json"
    original = manifiesto.read_bytes()
    assert ejecutar("compilar", invalido, "--output", salida).returncode == 1
    assert ejecutar("compilar", valido, "--output", salida).returncode == 2
    assert manifiesto.read_bytes() == original


def test_codigo_infraestructura_y_uso(tmp_path):
    assert ejecutar("compilar").returncode == 2
    assert ejecutar("inspeccionar", tmp_path / "inexistente.mvcdsl").returncode == 2
    archivo = tmp_path / "mal_utf8.mvcdsl"
    archivo.write_bytes(b"\xff")
    assert ejecutar("inspeccionar", archivo).returncode == 2
