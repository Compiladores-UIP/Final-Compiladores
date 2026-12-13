# Guion del video de sustentación (8 a 10 minutos)

Proyecto Final de Compiladores — **Compilador de esquemas de base de datos (EsquemaDSL)**
Ana Vallarino y Joshimar Osorio · Prof. Ricardo Wong

> Antes de grabar: abrir `CompiladorEsquemasBD.sln`, ejecutar la app web (F5) y dejar listo el Explorador de pruebas.
> Tener abierto SSMS (o DB Browser for SQLite) para ejecutar un script generado.
> Grabar a pantalla completa (1920×1080) con zoom del navegador al 110 %.

| Tiempo | Quién | Qué se muestra | Qué se dice (puntos clave) |
|---|---|---|---|
| 0:00 – 0:40 | Ana | Página de inicio | Presentación, curso y profesor. Proyecto 3: compilador de esquemas de base de datos. Objetivo: de un DSL propio a scripts SQL ejecutables con tablas, llaves, relaciones y restricciones. |
| 0:40 – 1:40 | Ana | Página **Lenguaje** y `02_biblioteca.esq` en el editor | El lenguaje: `BASEDATOS`, `TABLA`, columnas `Nombre: TIPO restricciones`, `FK`, `EN_BORRAR`, `VERIFICAR`, `INDICE`. Gramática EBNF y por qué es LL(1). |
| 1:40 – 2:30 | Joshimar | Visual Studio: `Lexico/AnalizadorLexico.cs` + pestaña **Tokens** | El scanner como autómata finito: lee carácter por carácter, reconoce operadores de dos caracteres (`>=`, `<>`), guarda línea y columna, ignora comentarios. Mostrar los 246 tokens. |
| 2:30 – 3:20 | Joshimar | `Sintactico/AnalizadorSintactico.cs` + pestaña **AST** | Parser descendente recursivo: un método por regla (`ParsearTabla`, `ParsearColumna`, `ParsearRestriccion`...). Construye el AST; mostrar el árbol con líneas y columnas. |
| 3:20 – 4:30 | Ana | `Semantico/AnalizadorSemantico.cs` + pestaña **Tabla de símbolos** | Ámbito global (tablas e índices) y un ámbito por tabla (columnas). Validaciones: una PK por tabla, FK hacia tabla y columna existentes que sean PK o UNICO, tipos compatibles, DEFECTO y VERIFICAR según el tipo, restricciones contradictorias. FK inferida de `AutorId`. Orden de creación (Kahn) y detección de ciclos. Representación intermedia `ModeloEsquema`. |
| 4:30 – 5:30 | Ana | Editor con errores (pegar `ejemplos/invalidos/e08...` y `e04...`) | Manejo de errores: códigos LEX/SIN/SEM, línea y columna, sugerencias («¿Quiso decir 'Cliente'?», `UNIQUE` → `UNICO`), recuperación en modo pánico, el semántico no corre si hay errores sintácticos. Clic en un error → el editor salta a la línea. |
| 5:30 – 6:40 | Joshimar | Pestañas **Scripts SQL**, **Diagrama ER** y **Ejecución** | Un script por motor: diferencias (`IDENTITY` / `AUTO_INCREMENT` / `GENERATED AS IDENTITY`, `NVARCHAR` / `VARCHAR`, `BIT` / `BOOLEAN`). En SQL Server y PostgreSQL las FK se crean después de todas las tablas. Diagrama ER generado. Fase 5: el script SQLite se ejecuta en memoria y se leen las tablas y FK creadas. Descargar el `.zip` y ejecutar `sqlserver.sql` en SSMS. |
| 6:40 – 7:50 | Ana | **Esquemas (CRUD)** y **Historial** | Crear un esquema → se guarda → compilar → queda en el historial con sus tablas. Editar, buscar, filtrar por estado, eliminar (cascada). La base de la aplicación está escrita en EsquemaDSL (`database/esquema_aplicacion.esq`) y sus scripts los generó el propio compilador. SQLite por defecto y SQL Server con un cambio en `appsettings.json`. |
| 7:50 – 9:00 | Joshimar | Explorador de pruebas y consola `esqc` | Ejecutar las 135 pruebas (todas en verde). Casos válidos e inválidos con `// ESPERADO:`; las pruebas ejecutan los scripts generados en SQLite. Ejecutar `esqc ejemplos/validos/04_empresa.esq --sql mysql` y mostrar la advertencia de dependencia circular. |
| 9:00 – 9:50 | Ana y Joshimar | Diagrama de arquitectura (docs) | Conclusiones: fases separadas, AST → tabla de símbolos → RI → generación; los scripts se validaron en PostgreSQL, MariaDB y SQLite; el CRUD administra esquemas y compilaciones. Cierre. |

## Preguntas probables del profesor (respuestas cortas)

- **¿Por qué no usaron ANTLR?** Para implementar y poder explicar cada fase; la gramática es LL(1) y un parser descendente recursivo es suficiente.
- **¿Qué pasa si hay un error sintáctico?** Se registra con su posición y el parser se sincroniza en la siguiente columna, el cierre de la tabla o la siguiente `TABLA` (modo pánico) para seguir reportando errores. El semántico no se ejecuta para evitar errores en cascada.
- **¿Cómo resuelven `FK(Autor)` si Autor está declarada después?** La primera pasada semántica declara todas las tablas en el ámbito global antes de analizar las columnas.
- **¿Cómo se sabe a qué tabla apunta `AutorId: ENTERO FK`?** Se infiere del nombre: `<Tabla>Id`. Si no se puede deducir, error SEM011; si se dedujo, advertencia ADV002.
- **¿En qué orden se crean las tablas?** Ordenamiento topológico (algoritmo de Kahn) sobre el grafo de llaves foráneas. Si hay un ciclo (Departamento ↔ Empleado), se reporta ADV006 y el script funciona igual: en SQL Server y PostgreSQL las FK se agregan al final con `ALTER TABLE`, en MySQL se desactiva temporalmente `FOREIGN_KEY_CHECKS` y SQLite admite referencias a tablas posteriores.
- **¿Qué es la representación intermedia?** `ModeloEsquema`: el esquema validado con tipos, longitudes, llaves y relaciones ya resueltos y el orden de creación; los cuatro generadores SQL trabajan sobre ella.
- **¿Por qué `RESTRINGIR` sale como `NO ACTION` en SQL Server?** SQL Server no tiene `RESTRICT`; `NO ACTION` produce el mismo efecto (rechaza el borrado si hay filas hijas).
- **¿Los scripts se pueden ejecutar dos veces?** Sí: usan `IF NOT EXISTS` / `IF OBJECT_ID` y las FK se agregan solo si no existen.
- **¿Dónde se guarda el CRUD?** Tablas `EsquemasBD`, `Compilaciones` y `TablasGeneradas` (1:N en cascada) con Entity Framework Core.
