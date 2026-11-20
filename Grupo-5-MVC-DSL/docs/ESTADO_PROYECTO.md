# Estado del proyecto

Universidad Interamericana de Panamá · Compiladores · Grupo 5  
Pruebas de referencia del 9 de noviembre de 2026

La [matriz de aceptación](MATRIZ_ACEPTACION.md) vincula cada criterio con las pruebas y capturas del [índice de evidencias](evidencias/README.md).

| Fase | Comandos y resultados | Evidencia |
| --- | --- | --- |
| 0 · Preparación | Se revisaron los apartados 2, 7 y 14–18 de la guía técnica del curso. Se instaló un entorno aislado Python 3.12.14 con dependencias fijadas. `python -m pip check` pasó. | [Instalación](evidencias/instalacion_y_paquete.txt) |
| 1 · Lenguaje | `python -m mvc_dsl inspeccionar ejemplos/entrada/biblioteca.mvcdsl --json` mostró fuente, tokens y AST. Los ejemplos léxico y sintáctico salieron con código 1 y ubicaciones 4:24 y 4:3. | [E02](evidencias/E02_fuente_tokens.png), [E04](evidencias/E04_diagnosticos.txt) |
| 2 · Semántica | `python -m pytest -q tests/test_compilador.py` pasó 59 casos sin BD. Inventario resolvió la referencia adelantada y ordenó Categoria antes de Producto. El ejemplo semántico devolvió SEM_TIPO y SEM_FK con ubicación y sin IR. | [E03](evidencias/E03_ast_simbolos_ir.png), [JSON de inventario](evidencias/inventario_inspeccion.json), [pruebas](../tests/test_compilador.py) |
| 3 · Generación | `python -m mvc_dsl compilar ejemplos/entrada/biblioteca.mvcdsl --output ejemplos/salida/biblioteca` y el comando equivalente para inventario generaron 38 archivos más manifiesto por dominio. Se verificaron determinismo, destino existente, fallo de escritura y el reintento de un renombrado transitorio de Windows. | [E05](evidencias/E05_generacion.txt), [salidas](../ejemplos/salida/) |
| 4 · CRUD, SQL y seguridad | Alembic aplicó las revisiones de catálogo y biblioteca en SQLite 3.53.1. Edge comprobó CRUD, persistencia al reiniciar, FK, permisos e historial. Se exportaron tres DDL con `upgrade head --sql` y el dialecto MSSQL. La ejecución en SQL Server real está pendiente. | [E06](evidencias/E06_recorrido_sqlite.txt), [E08–E09](evidencias/E08_E09_catalogo_sqlite.txt), [scripts](../db/) |
| 5 · Empaque y validación | `python -m pytest -q -rs --basetemp build/qa_final` devolvió 80 aprobadas y 4 omitidas en 18.34 s. `python -m pytest -v -s -m sqlserver --basetemp build/qa_sql` seleccionó los 4 casos de SQL Server, omitidos por falta de URL de prueba. Biblioteca arrancó desde una salida nueva y un entorno sin el compilador. El wheel instalado pudo compilar inventario. Build Tools validó la configuración de la solución y `python iniciar_catalogo.py` respondió HTTP 200 con SQLite fuera del IDE. | [E10](evidencias/E10_pytest.txt), [perfil SQL](evidencias/E10_sqlserver.txt), [instalación y empaque](evidencias/instalacion_y_paquete.txt) |
| 6 · Evidencias | El informe reúne los diagramas, la gramática, los resultados y las capturas E02–E06, E08 y E09. | [PDF](Informe_Tecnico_Grupo5_MVC_DSL.pdf), [índice](evidencias/README.md) |

El 18 de noviembre de 2026 se instaló el proyecto desde una copia del repositorio compartido con Python 3.12.14. `python -m pip check` pasó y `python -m pytest -q -rs` devolvió 80 pruebas aprobadas y 4 omitidas en 20.47 s. Las pruebas omitidas corresponden a SQL Server. Los archivos preparados en Git se compararon con los manifiestos de biblioteca e inventario.

## Pendientes del grupo

1. Preparar la instancia y las bases exclusivas de demostración y prueba con [los pasos del README](../README.md#sql-server-de-demostración). Aplicar ambas migraciones, correr `python -m pytest -v -s -m sqlserver` con las dos URL de prueba y registrar la salida real en E10. Repetir el CRUD y capturar E07 con `db/verificar_biblioteca.sql` y `db/verificar_catalogo.sql`. El entorno actual tenía ODBC 17 pero el motor Docker no estaba iniciado y no se encontró una instancia SQL Server.
2. Abrir la solución con **Desarrollo de Python**, seleccionar el entorno Python 3.12, ejecutar con F5 y capturar E01. Confirmar con el docente la equivalencia de `.pyproj` con la lista de entrega que cita `.csproj`. Solo Build Tools se encontraba disponible.

