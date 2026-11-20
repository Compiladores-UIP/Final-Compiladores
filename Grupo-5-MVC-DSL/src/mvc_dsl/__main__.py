"""Interfaz de terminal del compilador."""

import argparse
import json
import sys
from pathlib import Path

from . import analizar


def main(argv: list[str] | None = None) -> int:
    for flujo in (sys.stdout, sys.stderr):
        if hasattr(flujo, "reconfigure"):
            flujo.reconfigure(errors="backslashreplace")
    parser = argparse.ArgumentParser(prog="mvc_dsl", description="Compilador MVC-DSL")
    comandos = parser.add_subparsers(dest="comando", required=True)
    inspeccion = comandos.add_parser("inspeccionar", help="Mostrar fuente y fases de análisis")
    inspeccion.add_argument("archivo", type=Path)
    inspeccion.add_argument("--json", action="store_true", help="Emitir un único documento JSON")
    compilacion = comandos.add_parser("compilar", help="Generar un proyecto MVC autónomo")
    compilacion.add_argument("archivo", type=Path)
    compilacion.add_argument("--output", required=True, type=Path, help="Directorio de salida nuevo")
    args = parser.parse_args(argv)

    try:
        fuente = args.archivo.read_text(encoding="utf-8")
    except (OSError, UnicodeError):
        print(f"No se pudo leer el archivo UTF-8 {args.archivo}.", file=sys.stderr)
        return 2

    resultado = analizar(fuente, args.archivo.as_posix())
    if args.comando == "inspeccionar":
        if args.json:
            print(json.dumps(resultado.a_dict(), indent=2, ensure_ascii=True))
        else:
            datos = resultado.a_dict()
            print(f"Fuente · {resultado.origen}\n{resultado.fuente}")
            for clave, titulo in (("tokens", "Tokens"), ("ast", "AST"), ("simbolos", "Símbolos"), ("ir", "IR")):
                if datos[clave] is not None:
                    print(f"\n{titulo}\n{json.dumps(datos[clave], indent=2, ensure_ascii=False)}")
            if not resultado.correcto:
                print(f"\nDiagnósticos\n{resultado.formatear_diagnosticos()}")
        return 0 if resultado.correcto else 1

    if not resultado.correcto:
        print(resultado.formatear_diagnosticos(), file=sys.stderr)
        return 1

    from .generador import ErrorGeneracion, generar

    try:
        manifiesto = generar(resultado.ir, resultado.fuente, args.output)
    except ErrorGeneracion as error:
        print(f"No se pudo generar la aplicación. {error}", file=sys.stderr)
        return 2

    print(f"Proyecto {manifiesto['proyecto']} generado en {args.output}.")
    print(f"Manifiesto con {len(manifiesto['archivos'])} archivos.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
