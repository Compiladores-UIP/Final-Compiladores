# Lenguaje y modelo de ejecución

```mermaid
flowchart LR
    A[Fuente DSL] --> B[Tokens]
    B --> C[AST]
    C --> D[Validación semántica]
    D --> E[Modelo y artefactos]
    E --> F[API publicada]
```

## Gramática EBNF

```ebnf
programa = "RECURSO", identificador, "{", campo, {campo}, "}",
           "OPERACIONES", "{", operacion, {operacion}, "}" ;
campo = identificador, ":", tipo ;
tipo = "entero" | "texto" | "decimal" | "booleano" | "fecha" ;
operacion = "GET" | "POST" | "PUT" | "DELETE" ;
identificador = letra_ascii, {letra_ascii | digito | "_"} ;
comentario = "//", {caracter_excepto_salto_de_linea} ;
```

La fuente define un recurso. El lexer conserva las posiciones de los tokens para localizar errores. El parser comprueba la estructura y construye un AST con los campos y operaciones. La validación semántica exige `id: entero`, comprueba los tipos y rechaza campos y métodos duplicados.

## Publicación y datos

El estudio guarda versiones de la fuente y distingue el borrador de la compilación publicada. Los modelos publicados validan los campos que recibe cada operación. Los endpoints y la especificación OpenAPI se generan a partir del mismo modelo.

La versión web permite descargar artefactos JavaScript, JSON y OpenAPI. La versión local también genera un proyecto C# y migraciones para su base de datos. Los dos entornos permiten probar el CRUD desde el estudio.

Consulta el [manual interactivo](https://forja-eight-mu.vercel.app/manual) para recorrer el ejemplo de Producto.
