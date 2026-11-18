# Matriz de aceptación

Pruebas de referencia del 9 de noviembre de 2026. Los puntos corresponden a la rúbrica escrita del apartado 16 de la guía técnica del curso.

| ID | Estado | Comprobación y evidencia |
| --- | --- | --- |
| LEX | Verificado | Comentarios, CRLF, posiciones y carácter ilegal. [Pruebas](../tests/test_compilador.py), [E02](evidencias/E02_fuente_tokens.png) y [E04](evidencias/E04_diagnosticos.txt). |
| SIN | Verificado | AST serializable, delimitadores, EOF y texto sobrante. [CLI](../tests/test_cli.py), [JSON](evidencias/biblioteca_inspeccion.json) y [E04](evidencias/E04_diagnosticos.txt). |
| SEM | Verificado | Referencia adelantada, nombres y slugs, duplicados, tipos, PK/FK, cardinalidad y ciclos. [Pruebas](../tests/test_compilador.py), [E03](evidencias/E03_ast_simbolos_ir.png) e [inventario](evidencias/inventario_inspeccion.json). |
| GEN | Verificado | Dos dominios, igualdad byte a byte, fallo de escritura, destino existente y DSL inválido sin salida. Biblioteca arrancó con migración y CRUD en un entorno limpio. [Pruebas](../tests/test_generado.py), [E05](evidencias/E05_generacion.txt) y [recorrido](evidencias/E06_recorrido_sqlite.txt). |
| CAT | Verificado con SQLite | CRUD de borrador, versión previa conservada, compilaciones válida e inválida, historial y descargas autorizadas. [Pruebas](../tests/test_catalogo.py), [E09](evidencias/E09_01_catalogo_versiones_historial.png) y [registro HTTP](evidencias/E08_E09_catalogo_sqlite.txt). |
| MVC | Verificado con SQLite | CRUD confirmado en Autor y Libro. Consulta tras reinicio, conflicto del padre y borrado después de la hija. [Detalle](evidencias/E06_02_detalle_persistido.png), [bloqueo](evidencias/E06_03_bloqueo_autor.png) y [registro HTTP](evidencias/E06_recorrido_sqlite.txt). |
| DATOS | Verificado con SQLite | Duplicados, FK inexistente, rango INT, UTF-16, fecha inválida, precisión, escala, cero y falso. [Pruebas de salida](../tests/test_generado.py). |
| SEG | Verificado con SQLite | Sesión, rol, CSRF, escape HTML, descarga restringida, rollback y errores controlados. [403 en catálogo](evidencias/E08_02_catalogo_operador_403.png) y [403 en biblioteca](evidencias/E08_01_operador_mvc.png). |
| SQL | Implementado | [Migración de catálogo](../migrations_catalogo/versions/catalogo_0001.py), [migración de biblioteca](../ejemplos/salida/biblioteca/migrations/versions/0001_inicial.py) y [DDL offline](../db/biblioteca_inicial_mssql.sql). Pendiente ejecutar en la instancia de entrega, guardar revisión, FK y JOIN tras reinicio (E07) y pasar el perfil SQL Server (E10). |
| VS | Implementado | [Solución](../Grupo5_MvcDsl.sln), [proyecto](../Grupo5_MvcDsl.pyproj) y [arranque](../iniciar_catalogo.py). Pendientes apertura, intérprete y F5 en el IDE (E01) y aceptación docente de la equivalencia. |
| DOC | Implementado | [README](../README.md), [gramática](GRAMATICA.md) e [informe técnico](Informe_Tecnico_Grupo5_MVC_DSL.pdf). Instalación autónoma comprobada con SQLite. Pendiente repetirla con SQL Server y registrar E01 y E07. |

## Rúbrica escrita

| Criterio | Puntos | Evidencia del 9 de noviembre de 2026 | Estado |
| --- | ---: | --- | --- |
| Lenguaje y gramática | 10 | [EBNF, tokens y reglas](GRAMATICA.md), [ejemplos](../ejemplos/entrada/) | Verificado |
| Análisis léxico y sintáctico | 20 | LEX/SIN, [E02](evidencias/E02_fuente_tokens.png), [E03](evidencias/E03_ast_simbolos_ir.png) y [E04](evidencias/E04_diagnosticos.png) | Verificado |
| Análisis semántico | 10 | SEM, [E03](evidencias/E03_ast_simbolos_ir.png) y [E04](evidencias/E04_diagnosticos.png) | Verificado |
| Generación y ejecución | 20 | GEN, [E05](evidencias/E05_generacion.png) y [E06](evidencias/E06_recorrido_sqlite.txt). E07 pendiente. | Verificado con SQLite |
| CRUD y persistencia | 15 | MVC/CAT, [E06](evidencias/E06_recorrido_sqlite.txt) y [E09](evidencias/E08_E09_catalogo_sqlite.txt). SQL y E07 pendientes. | Verificado con SQLite |
| Seguridad y errores | 10 | SEG, [E04](evidencias/E04_diagnosticos.txt) y [E08](evidencias/E08_02_catalogo_operador_403.png) | Verificado con SQLite |
| Pruebas | 5 | [E10](evidencias/E10_pytest.txt) y [perfil SQL Server](evidencias/E10_sqlserver.txt) | Implementado, perfil SQL Server pendiente |
| Documentación técnica | 5 | [Informe técnico](Informe_Tecnico_Grupo5_MVC_DSL.pdf), diagramas, [capturas](evidencias/), [gramática](GRAMATICA.md) y [README](../README.md) | Implementado, E01 y E07 pendientes |
| **Subtotal del alcance del Grupo 5** | **95** | Cobertura y verificaciones pendientes. | |
