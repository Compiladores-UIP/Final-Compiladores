# Índice de evidencias

Ejecución de referencia del 9 de noviembre de 2026. Los extractos E02–E05 provienen de archivos y salidas reales. E06, E08 y E09 son capturas en Edge con SQLite. El perfil SQL Server se registra por separado.

| ID | Evidencia |
| --- | --- |
| E01 | Pendiente. Capturar el proyecto Python y su ejecución en Visual Studio. |
| E02 | [Fuente y tokens](E02_fuente_tokens.png) y [JSON completo](biblioteca_inspeccion.json). |
| E03 | [AST, símbolos e IR](E03_ast_simbolos_ir.png). [Inventario](inventario_inspeccion.json) resuelve la referencia adelantada. |
| E04 | [Extractos](E04_diagnosticos.png) y [salida de los tres comandos](E04_diagnosticos.txt). |
| E05 | [Generación](E05_generacion.png) y [comando, manifiesto y rutas](E05_generacion.txt). |
| E06 | [Alta de Libro](E06_01_alta_libro.png), [detalle tras reiniciar](E06_02_detalle_persistido.png), [conflicto del padre](E06_03_bloqueo_autor.png) y [recorrido HTTP](E06_recorrido_sqlite.txt). |
| E07 | Pendiente. Guardar revisión, FK, versión del motor y JOIN después del reinicio en SQL Server. |
| E08 | [Sesión Operador](E08_01_catalogo_sesion_operador.png), [POST 403 del catálogo](E08_02_catalogo_operador_403.png) y [403 en biblioteca](E08_01_operador_mvc.png). |
| E09 | [Versiones e historial](E09_01_catalogo_versiones_historial.png), [borrador eliminado](E09_02_catalogo_borrador_eliminado.png) y [registro HTTP](E08_E09_catalogo_sqlite.txt). |
| E10 | [Suite pytest](E10_pytest.txt) y [perfil SQL Server](E10_sqlserver.txt). |

Para reproducir los extractos y el recorrido web, sigue la instalación del [README](../../README.md) y la [gramática](../GRAMATICA.md). Las capturas de entrega deben ocultar las variables de entorno, contraseñas y tokens.
