# Gramática de MVC-DSL

Cada archivo UTF-8 declara un proyecto. Los saltos CRLF y CR se normalizan a LF antes del análisis. El lexer cuenta caracteres desde 0 para los desplazamientos y desde 1 para las líneas y columnas. El extremo final de un intervalo queda excluido. Los comentarios `//` se consumen hasta el siguiente salto de línea. Las palabras clave distinguen mayúsculas y minúsculas.

| Token | Reconocimiento |
| --- | --- |
| Palabras clave | `PROYECTO`, `ENTIDAD`, `RELACION`, `POR`, `PK`, `AUTO`, `REQUERIDO`, `UNICO`, `FK` |
| `IDENT` | `[A-Za-z_][A-Za-z0-9_]*`, incluidos los nombres de tipo |
| `INT` | `[0-9]+` |
| Signos | `{ } ( ) : ; , .` |
| `EOF` | Token de longitud cero al final de la fuente normalizada |

## EBNF

```ebnf
programa     = "PROYECTO", IDENT, "{", declaracion, { declaracion }, "}", EOF ;
declaracion  = entidad | relacion ;
entidad      = "ENTIDAD", IDENT, "{", campo, { campo }, "}" ;
campo        = IDENT, ":", tipo, { modificador }, ";" ;
tipo         = IDENT, [ "(", INT, [ ",", INT ], ")" ] ;
modificador  = "PK" | "AUTO" | "REQUERIDO" | "UNICO"
             | "FK", IDENT, ".", IDENT ;
relacion     = "RELACION", IDENT, cardinalidad, IDENT, "POR", IDENT, ";" ;
cardinalidad = extremo, ":", extremo ;
extremo      = INT | IDENT ;
```

El parser examina un token para decidir qué regla aplicar. El AST conserva declaraciones, modificadores y argumentos en el orden en que aparecen. Los argumentos de tipo guardan sus dígitos como texto hasta que la semántica los valida y convierte en enteros. La representación JSON incluye la clase de cada nodo en la propiedad `nodo`.

## Tipos y restricciones

| Tipo | Parámetros | SQL Server |
| --- | --- | --- |
| `ENTERO` | Ninguno | `INT` |
| `TEXTO(n)` | `1 ≤ n ≤ 4000`, hasta 450 unidades UTF-16 con `UNICO` | `NVARCHAR(n)` |
| `DECIMAL(p,s)` | `1 ≤ p ≤ 18` y `0 ≤ s ≤ p` | `NUMERIC(p,s)` |
| `BOOLEANO` | Ninguno | `BIT` |
| `FECHA` | Ninguno | `DATE` |

El primer paso semántico registra entidades y campos con su posición. Los proyectos y campos usan `snake_case` ASCII y las entidades empiezan en mayúscula y admiten letras ASCII y dígitos. El límite es de 48 caracteres. Se comprueban palabras reservadas de Python y colisiones con nombres del sistema, módulos, rutas, ORM y formularios. Los slugs separan palabras y siglas con guion bajo. Se usan también para los módulos, rutas y tablas y deben ser únicos bajo una comparación sin distinción de mayúsculas.

El segundo paso valida tipos, modificadores y referencias, incluidas las declaraciones adelantadas. Cada entidad debe tener una PK `id: ENTERO PK AUTO;`. Las FK son campos `ENTERO REQUERIDO` y apuntan al `id` de otra entidad. Una FK debe corresponder a una sola relación `1:N` y no admite `UNICO`. En los campos ordinarios, `UNICO` exige `REQUERIDO`. La IR registra las claves resueltas, los nombres normalizados y el orden de creación con los padres antes que sus hijas. Los ciclos se rechazan.

## Inspección

```powershell
python -m mvc_dsl inspeccionar ejemplos/entrada/biblioteca.mvcdsl --json
python -m mvc_dsl inspeccionar ejemplos/entrada/inventario.mvcdsl --json
python -m mvc_dsl inspeccionar ejemplos/entrada/invalido_semantico.mvcdsl
```

La inspección JSON contiene `fuente`, `origen`, `tokens`, `ast`, `simbolos`, `ir` y `diagnosticos`. Un error léxico conserva los tokens reconocidos. Un error sintáctico indica el primer token inesperado. Un error semántico conserva AST y símbolos, con la IR ausente. Los códigos `LEX_CARACTER`, `SIN_ESPERADO`, `SEM_TIPO`, `SEM_DUPLICADO`, `SEM_PK`, `SEM_FK` y `SEM_RELACION` permiten vincular cada fallo a su fase. Los ejemplos válidos e inválidos están en [ejemplos de entrada](../ejemplos/entrada/).
