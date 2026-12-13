# Gramática de EsquemaDSL (EBNF)

Archivos con extensión `.esq`. Los símbolos entre comillas son terminales; `{ }` = repetición (0 o más), `[ ]` = opcional, `|` = alternativa.

```ebnf
programa         = [ basedatos ] { tabla | indice } EOF ;

basedatos        = "BASEDATOS" IDENT [ "{" { opcionBd } "}" ] ;
opcionBd         = "DESCRIPCION" CADENA
                 | "MOTOR" motor ;
motor            = "SQLSERVER" | "MYSQL" | "POSTGRESQL" | "SQLITE" ;

tabla            = "TABLA" IDENT "{" { columna | restriccionTabla } "}" ;
columna          = IDENT ":" tipo { restriccion } ;
tipo             = ( TIPO_DATO | IDENT ) [ "(" NUMERO [ "," NUMERO ] ")" ] ;
                   (* un IDENT como tipo produce el error semántico SEM003 *)

restriccion      = "PK" | "UNICO" | "NO_NULO" | "NULO" | "AUTOINCREMENTO"
                 | "FK" [ "(" IDENT [ "." IDENT ] ")" ]
                 | ( "EN_BORRAR" | "EN_ACTUALIZAR" ) accion
                 | "DEFECTO" valor
                 | "VERIFICAR" "(" condicion ")" ;
accion           = "CASCADA" | "RESTRINGIR" | "NULO" ;

valor            = NUMERO | CADENA | "VERDADERO" | "FALSO" | "AHORA" | "NULO" ;
condicion        = operador valor
                 | "ENTRE" valor "Y" valor
                 | "EN" "(" valor { "," valor } ")" ;
operador         = ">" | ">=" | "<" | "<=" | "=" | "<>" | "!=" ;

restriccionTabla = ( "PK" | "UNICO" ) "(" IDENT { "," IDENT } ")" ;

indice           = "INDICE" IDENT "EN" IDENT "(" IDENT { "," IDENT } ")" [ "UNICO" ] ;
```

## Tokens (léxico)

| Token | Patrón / lexemas |
|---|---|
| Estructura | `BASEDATOS` `TABLA` `INDICE` `EN` `DESCRIPCION` `MOTOR` |
| Restricciones | `PK` `FK` `UNICO` `NO_NULO` `NULO` `AUTOINCREMENTO` `DEFECTO` `VERIFICAR` `ENTRE` `Y` `EN_BORRAR` `EN_ACTUALIZAR` `CASCADA` `RESTRINGIR` |
| Literales reservados | `VERDADERO` `FALSO` `AHORA` |
| Motores | `SQLSERVER` `MYSQL` `POSTGRESQL` `SQLITE` |
| `TIPO_DATO` | `ENTERO` `ENTERO_LARGO` `DECIMAL` `REAL` `TEXTO` `TEXTO_LARGO` `CARACTER` `BOOLEANO` `FECHA` `FECHAHORA` `UUID` |
| `IDENT` | `[A-Za-z_][A-Za-z0-9_]*` (máximo 128 caracteres, solo ASCII) |
| `NUMERO` | `-?[0-9]+(\.[0-9]+)?` |
| `CADENA` | `"..."` con escapes `\"` `\\` `\n` `\t` |
| Operadores | `>` `>=` `<` `<=` `=` `<>` `!=` |
| Símbolos | `{` `}` `(` `)` `:` `,` `.` |
| Comentarios (se ignoran) | `// hasta fin de línea` y `/* bloque */` |

Las palabras reservadas se escriben en MAYÚSCULAS: `TABLA` es palabra reservada y `tabla` es un identificador
(el compilador sugiere la corrección). También se reconocen las palabras de SQL más comunes y se sugiere su
equivalente: `UNIQUE` → `UNICO`, `NOT_NULL` → `NO_NULO`, `DEFAULT` → `DEFECTO`, `CHECK` → `VERIFICAR`,
`VARCHAR` → `TEXTO`, `INT` → `ENTERO`, `DATETIME` → `FECHAHORA`.

## Por qué es LL(1)

En cada punto de decisión basta un token de anticipación:

| Regla | Token que decide |
|---|---|
| `programa` | `BASEDATOS` → basedatos · `TABLA` → tabla · `INDICE` → indice · `EOF` → fin |
| `basedatos` | si sigue `{` hay bloque de opciones |
| `opcionBd` | `DESCRIPCION` / `MOTOR` |
| cuerpo de `tabla` | `IDENT` → columna · `PK` o `UNICO` → restricción de tabla · `}` → fin |
| `tipo` | si sigue `(` hay parámetros; si tras el número sigue `,` hay un segundo parámetro |
| `restriccion` | cada restricción empieza con una palabra distinta |
| `FK` | si sigue `(` hay tabla; si tras la tabla sigue `.` hay columna |
| `condicion` | operador → comparación · `ENTRE` → rango · `EN` → lista |
| `indice` | si tras `)` sigue `UNICO` el índice es único |

`NULO` aparece como restricción y como acción referencial, pero no hay ambigüedad: como acción solo puede ir
inmediatamente después de `EN_BORRAR` o `EN_ACTUALIZAR`. Lo mismo ocurre con `EN`, que dentro de `VERIFICAR`
abre una lista y en `INDICE` separa el nombre de la tabla.

Cada regla está implementada como un método de `src/CompiladorEsquemasBD.Core/Sintactico/AnalizadorSintactico.cs`
(`ParsearBaseDatos`, `ParsearTabla`, `ParsearColumna`, `ParsearTipo`, `ParsearRestriccion`, `ParsearCondicion`,
`ParsearValor`, `ParsearRestriccionTabla`, `ParsearIndice`).

## Recuperación de errores (modo pánico)

Cuando el parser encuentra un token inesperado registra el error (con línea, columna y sugerencia) y descarta
tokens hasta un punto de sincronización: el inicio de la siguiente columna (`IDENT :`), una restricción de tabla,
el `}` que cierra la tabla, o el siguiente `TABLA`, `INDICE` o `BASEDATOS`. Así reporta varios errores en una
sola compilación sin generar errores en cascada.
