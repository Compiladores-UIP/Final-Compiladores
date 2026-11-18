"""Verificaciones del compilador puro, sin Flask, migraciones ni base de datos."""

import json
from pathlib import Path

import pytest

from mvc_dsl import analizar


ENTRADAS = Path(__file__).resolve().parents[1] / "ejemplos" / "entrada"
PK = "id: ENTERO PK AUTO;"


def programa(campos="", entidades="", relaciones=""):
    return f"PROYECTO ejemplo {{ ENTIDAD Autor {{ {PK} {campos} }} {entidades} {relaciones} }}"


def libro(campo="autor_id: ENTERO REQUERIDO FK Autor.id;"):
    return f"ENTIDAD Libro {{ {PK} {campo} }}"


def test_lexico_crlf_comentarios_y_offsets():
    texto = "// @ comentario\r\nPROYECTO ejemplo {\r\n\tENTIDAD Autor { id: ENTERO PK AUTO; }\r\n}"
    resultado = analizar(texto)
    assert resultado.correcto
    assert "\r" not in resultado.fuente
    tokens = resultado.tokens
    assert [token.tipo.value for token in tokens] == [
        "PROYECTO", "IDENT", "{", "ENTIDAD", "IDENT", "{", "IDENT", ":", "IDENT",
        "PK", "AUTO", ";", "}", "}", "EOF",
    ]
    assert (tokens[0].linea, tokens[0].columna, tokens[0].span.inicio) == (2, 1, 16)
    assert (tokens[3].linea, tokens[3].columna) == (3, 2)
    for token in tokens:
        assert resultado.fuente[token.span.inicio:token.span.fin] == token.lexema
    assert tokens[-1].span.fin == len(resultado.fuente)


def test_lexico_informa_caracteres_ilegales_y_conserva_lo_reconocido():
    resultado = analizar("PROYECTO ejemplo {\r\n  @ ~\n}", "entrada.mvcdsl")
    assert [(d.codigo, d.linea, d.columna, d.encontrado) for d in resultado.diagnosticos] == [
        ("LEX_CARACTER", 2, 3, "@"), ("LEX_CARACTER", 2, 5, "~"),
    ]
    assert [token.lexema for token in resultado.tokens] == ["PROYECTO", "ejemplo", "{", "}", ""]
    assert resultado.ast is None and resultado.ir is None
    assert "entrada.mvcdsl:2:3: LEX_CARACTER" in resultado.formatear_diagnosticos()
    assert "    ^" in resultado.formatear_diagnosticos()


@pytest.mark.parametrize(("texto", "esperado", "encontrado"), [
    (programa().replace("AUTO;", "AUTO"), ";", "}"),
    (programa()[:-1] + "\r\n", "}", "EOF"),
    (programa() + " ENTIDAD", "EOF", "ENTIDAD"),
    (programa(relaciones="RELACION Autor 1 N Autor POR id;"), ":", "N"),
    ("PROYECTO ejemplo {}", "ENTIDAD o RELACION", "}"),
    ("PROYECTO ejemplo { ENTIDAD Autor {} }", "IDENT", "}"),
    (programa().replace("PROYECTO", "proyecto"), "PROYECTO", "proyecto"),
])
def test_sintaxis_reporta_el_primer_token_inesperado(texto, esperado, encontrado):
    resultado = analizar(texto)
    assert resultado.ast is None and resultado.ir is None
    assert len(resultado.diagnosticos) == 1
    d = resultado.diagnosticos[0]
    assert (d.codigo, d.esperado, d.encontrado) == ("SIN_ESPERADO", esperado, encontrado)
    assert d.linea >= 1 and d.columna >= 1
    if encontrado == "EOF":
        assert d.span.inicio == d.span.fin == len(resultado.fuente)
        assert (d.linea, d.columna) == (2, 1)
    else:
        assert resultado.fuente[d.span.inicio:d.span.fin] == encontrado


def test_biblioteca_serializa_fuente_tokens_ast_simbolos_e_ir():
    ruta = ENTRADAS / "biblioteca.mvcdsl"
    resultado = analizar(ruta.read_text(encoding="utf-8"), ruta.name)
    assert resultado.correcto
    datos = json.loads(json.dumps(resultado.a_dict()))
    assert datos["origen"] == "biblioteca.mvcdsl"
    assert datos["fuente"].startswith("PROYECTO biblioteca")
    assert datos["tokens"][0]["tipo"] == "PROYECTO"
    assert datos["ast"]["nodo"] == "ProyectoDecl"
    autor, libro_decl, relacion = datos["ast"]["declaraciones"]
    assert autor["nodo"] == libro_decl["nodo"] == "EntidadDecl"
    assert [campo["nombre"] for campo in autor["campos"]] == ["id", "nombre", "correo"]
    assert libro_decl["campos"][3]["tipo"]["argumentos"] == ["10", "2"]
    assert relacion["nodo"] == "RelacionDecl"
    assert relacion["cardinalidad"] == ["1", "N"]
    assert datos["simbolos"]["entidades"][1]["campos"][-1]["nombre"] == "autor_id"
    ir = datos["ir"]
    assert ir["orden_creacion"] == ["Autor", "Libro"]
    assert ir["relaciones"] == [{"padre": "Autor", "hija": "Libro", "campo": "autor_id", "cardinalidad": "1:N"}]
    libro_ir = ir["entidades"][1]
    assert libro_ir["ruta"] == "/libro"
    assert libro_ir["campos"][-1]["fk"] == {"entidad": "Autor", "tabla": "autor", "campo": "id"}
    assert [campo["tipo"]["sql"] for campo in libro_ir["campos"]] == [
        "INT", "NVARCHAR(180)", "INT", "NUMERIC(10,2)", "BIT", "DATE", "INT",
    ]


def test_referencia_adelantada_preserva_orden_declarado_y_ordena_creacion():
    ruta = ENTRADAS / "inventario.mvcdsl"
    resultado = analizar(ruta.read_text(encoding="utf-8"))
    assert resultado.correcto
    assert [entidad.nombre for entidad in resultado.ir.entidades] == ["Producto", "Categoria"]
    assert resultado.ir.orden_creacion == ("Categoria", "Producto")
    fk = resultado.ir.entidades[0].campos[-1].fk
    assert (fk.entidad, fk.tabla, fk.campo) == ("Categoria", "categoria", "id")


@pytest.mark.parametrize(("texto", "codigo"), [
    (programa("nombre: TEXTO(12); nombre: TEXTO(12);"), "SEM_DUPLICADO"),
    (programa("nombre: TEXTO(12); Nombre: TEXTO(12);"), "SEM_DUPLICADO"),
    (programa(entidades=f"ENTIDAD Autor {{ {PK} }}"), "SEM_DUPLICADO"),
    (programa(entidades=f"ENTIDAD HttpLibro {{ {PK} }} ENTIDAD HTTPLibro {{ {PK} }}"), "SEM_DUPLICADO"),
    (programa("class: TEXTO(12);"), "SEM_NOMBRE"),
    (programa("metadata: TEXTO(12);"), "SEM_NOMBRE"),
    (programa("validate_on_submit: TEXTO(12);"), "SEM_NOMBRE"),
    (programa().replace("PROYECTO ejemplo", "PROYECTO MiProyecto"), "SEM_NOMBRE"),
    (programa().replace("Autor", "Static"), "SEM_NOMBRE"),
    (programa().replace("Autor", "Usuario"), "SEM_NOMBRE"),
    (programa().replace("Autor", "Com1"), "SEM_NOMBRE"),
    (programa().replace("Autor", "A" * 49), "SEM_NOMBRE"),
    (programa("precio: MONEDA;"), "SEM_TIPO"),
    (programa("precio: DECIMAL(19,2);"), "SEM_TIPO"),
    (programa("precio: DECIMAL(4,5);"), "SEM_TIPO"),
    (programa("precio: DECIMAL(4);"), "SEM_TIPO"),
    (programa("nombre: TEXTO(0);"), "SEM_TIPO"),
    (programa("nombre: TEXTO(4001);"), "SEM_TIPO"),
    (programa("nombre: TEXTO(" + "9" * 5000 + ");"), "SEM_TIPO"),
    (programa("cuenta: ENTERO(1);"), "SEM_TIPO"),
    (programa("nombre: TEXTO(451) REQUERIDO UNICO;"), "SEM_UNICO"),
    (programa("nombre: TEXTO(12) UNICO;"), "SEM_UNICO"),
    (programa("nombre: TEXTO(12) REQUERIDO REQUERIDO;"), "SEM_MODIFICADOR"),
    (programa().replace(PK, "id: ENTERO;"), "SEM_PK"),
    (programa().replace(PK, "id: TEXTO(12) PK AUTO;"), "SEM_PK"),
    (programa().replace(PK, "id: ENTERO PK;"), "SEM_PK"),
    (programa().replace(PK, "clave: ENTERO PK AUTO;"), "SEM_PK"),
    (programa("clave: ENTERO PK AUTO;"), "SEM_PK"),
    (programa("clave: ENTERO AUTO;"), "SEM_PK"),
    (programa(entidades=libro("autor_id: ENTERO REQUERIDO FK Nadie.id;")), "SEM_FK"),
    (programa(entidades=libro("autor_id: ENTERO REQUERIDO FK Autor.falta;")), "SEM_FK"),
    (programa("alias: ENTERO;", entidades=libro("autor_id: ENTERO REQUERIDO FK Autor.alias;")), "SEM_FK"),
    (programa(entidades=libro("autor_id: ENTERO FK Autor.id;")), "SEM_FK"),
    (programa(entidades=libro("autor_id: ENTERO REQUERIDO UNICO FK Autor.id;")), "SEM_FK"),
    (programa(entidades=libro("autor_id: TEXTO(40) REQUERIDO FK Autor.id;")), "SEM_FK"),
    (programa(entidades=libro(), relaciones="RELACION Autor N:M Libro POR autor_id;"), "SEM_RELACION"),
    (programa(entidades=libro(), relaciones="RELACION Autor 1:1 Libro POR autor_id;"), "SEM_RELACION"),
    (programa(entidades=libro()), "SEM_RELACION"),
    (programa(entidades=libro(), relaciones="RELACION Autor 1:N Libro POR id;"), "SEM_RELACION"),
    (programa(entidades=libro() + f" ENTIDAD Editor {{ {PK} }}",
              relaciones="RELACION Editor 1:N Libro POR autor_id;"), "SEM_RELACION"),
    (programa(entidades=libro(), relaciones="RELACION Autor 1:N Libro POR autor_id;" * 2), "SEM_RELACION"),
    (programa("autor_id: ENTERO REQUERIDO FK Autor.id;", relaciones="RELACION Autor 1:N Autor POR autor_id;"), "SEM_RELACION"),
    (programa(
        "libro_id: ENTERO REQUERIDO FK Libro.id;",
        entidades=libro(),
        relaciones="RELACION Autor 1:N Libro POR autor_id; RELACION Libro 1:N Autor POR libro_id;",
    ), "SEM_RELACION"),
    ("PROYECTO ejemplo { RELACION Autor 1:N Libro POR autor_id; }", "SEM_ENTIDAD"),
])
def test_semantica_rechaza_esquemas_invalidos_sin_ir(texto, codigo):
    resultado = analizar(texto)
    assert resultado.ast is not None and resultado.simbolos is not None
    assert resultado.ir is None
    d = next(d for d in resultado.diagnosticos if d.codigo == codigo)
    assert d.fase == "semantica" and d.linea >= 1 and d.columna >= 1
    assert d.span.inicio < d.span.fin


@pytest.mark.parametrize("padre", ["Autor", "Nadie"])
def test_semantica_evita_cascada_por_fk_sin_destino(padre):
    resultado = analizar(programa(
        entidades=libro("autor_id: ENTERO REQUERIDO FK Nadie.id;"),
        relaciones=f"RELACION {padre} 1:N Libro POR autor_id;",
    ))
    assert resultado.ir is None
    assert [d.codigo for d in resultado.diagnosticos] == ["SEM_FK"]


def test_ast_conserva_duplicados_hasta_el_registro_de_simbolos():
    resultado = analizar(programa("nombre: TEXTO(12); nombre: ENTERO;"))
    assert [campo.tipo.nombre for campo in resultado.ast.entidades[0].campos] == ["ENTERO", "TEXTO", "ENTERO"]
    assert [campo.nombre for campo in resultado.simbolos.entidades[0].campos] == ["id", "nombre"]


def test_limites_de_tipos_y_modificadores_no_tienen_orden_fijo():
    resultado = analizar(programa(
        "texto: TEXTO(4000); alias: TEXTO(450) UNICO REQUERIDO; "
        "importe: DECIMAL(18,18); entero: DECIMAL(18,0);"
    ).replace("PK AUTO", "AUTO PK"))
    assert resultado.correcto
    clave, texto, alias, importe, entero = resultado.ir.entidades[0].campos
    assert (clave.pk, clave.auto, clave.requerido, clave.unico) == (True, True, True, True)
    assert (texto.tipo.argumentos, texto.requerido) == ((4000,), False)
    assert (alias.tipo.argumentos, alias.requerido, alias.unico) == ((450,), True, True)
    assert (importe.tipo.argumentos, entero.tipo.argumentos) == ((18, 18), (18, 0))
