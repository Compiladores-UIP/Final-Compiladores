<p align="center">
  <img src="docs/assets/banner.png" width="100%" alt="Forja · De tu lenguaje a tu API" />
</p>

<h1 align="center">Forja</h1>

<p align="center">Define un recurso, compila su API REST y prueba sus operaciones desde el estudio.</p>

<p align="center">
  <a href="package.json"><img src="https://img.shields.io/badge/Forja-1.0.0-E77950?style=flat-square" alt="Forja 1.0.0" /></a>
  <a href="https://nextjs.org/"><img src="https://img.shields.io/badge/Next.js-16-20262D?style=flat-square&amp;logo=nextdotjs&amp;logoColor=white" alt="Next.js 16" /></a>
  <a href="https://react.dev/"><img src="https://img.shields.io/badge/React-19-20262D?style=flat-square&amp;logo=react&amp;logoColor=61DAFB" alt="React 19" /></a>
  <a href="https://www.typescriptlang.org/"><img src="https://img.shields.io/badge/TypeScript-5-20262D?style=flat-square&amp;logo=typescript&amp;logoColor=3178C6" alt="TypeScript 5" /></a>
</p>
<p align="center">
  <a href="https://nodejs.org/"><img src="https://img.shields.io/badge/Node.js-24-20262D?style=flat-square&amp;logo=nodedotjs&amp;logoColor=5FA04E" alt="Node.js 24" /></a>
  <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10-20262D?style=flat-square&amp;logo=dotnet&amp;logoColor=white" alt=".NET 10" /></a>
  <a href="https://www.microsoft.com/sql-server/"><img src="https://img.shields.io/badge/SQL%20Server-Persistencia-20262D?style=flat-square" alt="Persistencia con SQL Server" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/Licencia-Apache%202.0-E77950?style=flat-square" alt="Licencia Apache 2.0" /></a>
</p>

<p align="center">
  <a href="https://forja-eight-mu.vercel.app/estudio"><img src="https://img.shields.io/badge/Abrir%20Forja-Estudio%20REST-E77950?style=for-the-badge&amp;logo=vercel&amp;logoColor=white" alt="Abrir el estudio de Forja" /></a>
</p>

<p align="center">
  <a href="https://forja-eight-mu.vercel.app/">Inicio</a> ·
  <a href="https://forja-eight-mu.vercel.app/estudio">Estudio</a> ·
  <a href="https://forja-eight-mu.vercel.app/manual">Manual interactivo</a> ·
  <a href="https://forja-eight-mu.vercel.app/ejemplos">Ejemplos</a> ·
  <a href="https://forja-eight-mu.vercel.app/cuenta">Cuenta</a> ·
  <a href="docs/ARQUITECTURA.md">Gramática</a>
</p>

## Sobre Forja

Forja es un estudio de compilación que transforma un lenguaje específico de dominio (DSL) en una API REST ejecutable. Su objetivo es mostrar el proceso completo, desde el análisis del código fuente hasta la publicación y prueba de los endpoints.

| Etapa | Resultado |
| --- | --- |
| **01 · Fuente** | Definición de recursos, campos y operaciones HTTP. |
| **02 · Análisis** | Tokens, árbol de sintaxis abstracta (AST) y diagnósticos. |
| **03 · Generación** | Modelos, rutas, documentación OpenAPI y artefactos. |
| **04 · API REST** | Publicación, pruebas desde Swagger y operaciones CRUD. |

**En este README:** [Demostración](#el-compilador-en-acción) · [Ejemplo DSL](#ejemplo-de-recurso) · [Requisitos](#requisitos-del-proyecto) · [Uso](#usa-el-estudio) · [Estructura](#estructura-del-proyecto) · [Desarrollo local](#desarrollo-local) · [Integrantes](#integrantes-del-grupo)

## El compilador en acción

<p align="center">
  <img src="docs/assets/forja-demo.gif" width="100%" alt="Forja detecta un tipo inválido en Producto, compila el DSL corregido, muestra los tokens y el AST, y crea, consulta, actualiza y elimina un registro desde el Estudio." />
</p>

El recorrido muestra el diagnóstico de un tipo inválido, la compilación del DSL corregido y la salida en Swagger. En **Datos**, el ejemplo crea un cuaderno, consulta su precio, lo cambia y confirma su eliminación.

## Ejemplo de recurso

```text
RECURSO Producto {
  id: entero
  nombre: texto
  precio: decimal
}

OPERACIONES { GET POST PUT DELETE }
```

| Operación | Ruta | Resultado |
| --- | --- | --- |
| `GET` | `/api/productos` | Lista los productos |
| `POST` | `/api/productos` | Crea un producto |
| `GET` | `/api/productos/{id}` | Consulta un producto |
| `PUT` | `/api/productos/{id}` | Actualiza un producto |
| `DELETE` | `/api/productos/{id}?confirm=true` | Elimina el producto indicado |

En la web, usa el prefijo `/backend` al llamar a estas rutas. Los campos y métodos admitidos se derivan de la definición publicada.

## Requisitos del proyecto

La consigna pedía diseñar un lenguaje para describir APIs REST y transformar ese código fuente en una API ejecutable. En Forja, la evidencia de esa transformación está en el **Compilador**. Las secciones **Recursos** y **Datos** permiten comprobar el CRUD de las definiciones y de los registros que produce la API.

| Requisito | Cómo se implementó | Dónde comprobarlo |
| --- | --- | --- |
| Lenguaje propio | El DSL usa `RECURSO` para declarar campos tipados y `OPERACIONES` para elegir los métodos HTTP. | [Gramática EBNF](docs/ARQUITECTURA.md#gramática-ebnf) y [fuente de Producto](examples/producto.rest). |
| Análisis léxico y sintáctico | El lexer genera tokens con línea y columna. El parser construye un AST con el nombre del recurso, sus campos y sus operaciones. | Pestañas **Tokens** y **AST** del Compilador. [Implementación en C#](backend/Forja.Api/Compiler/DslCompiler.cs). |
| Validación semántica y errores controlados | Se comprueba que exista `id: entero`, que los tipos sean válidos y que los campos y métodos sean únicos. La persistencia impide registrar nombres o rutas duplicados. | Compila el [ejemplo inválido](examples/tipo-invalido.rest) y revisa el diagnóstico. [Pruebas del compilador](backend/Forja.Tests/CompilerTests.cs). |
| Generación y ejecución de una API REST | La versión web publica el modelo y genera artefactos JavaScript, JSON y OpenAPI. La versión local genera un proyecto ASP.NET Core con el modelo C#, el controlador, el `DbContext` y el script `migration.sql`. Al compilar en local, Forja construye e inicia la API generada. | **Artefactos** para inspeccionar la salida y **Endpoints** para llamar a la API o abrir Swagger. [Generador C#](backend/Forja.Api/Compiler/ProjectGenerator.cs). |
| Persistencia y trazabilidad | Las definiciones, versiones del DSL, compilaciones y artefactos quedan guardados. La API publicada persiste los registros de negocio. En local se usa SQL Server con EF Core y en la web, persistencia SQL. | **Recursos**, **Historial** y **Datos**. [Modelo de persistencia local](backend/Forja.Api/Data/StudioDb.cs) y [prueba de integración](scripts/integration.mjs). |
| Validación y seguridad de las escrituras | El servidor valida los identificadores y el cuerpo según el modelo, exige credenciales para escribir y confirmación para eliminar. La versión local usa EF Core y la web usa consultas parametrizadas. | [Prueba de integración](scripts/integration.mjs) y [prueba de aislamiento entre cuentas](backend/edge/accounts.test.mjs). |

La interfaz en React y Next.js presenta los resultados. El backend orquesta la compilación y la publicación. En la implementación local, `ResourceDefinition`, `FieldDefinition` y `EndpointDefinition` representan el recurso, los campos y las rutas. `SourceVersion`, `Compilation` y `GeneratedArtifact` vinculan cada versión del código con su ejecución y su salida. El proyecto generado define la entidad de negocio, como `Producto`.

### Los dos CRUD

| Operación | Definiciones del DSL en **Recursos** | Registros de negocio en **Datos** |
| --- | --- | --- |
| Crear | Guarda una definición en borrador. | Registra un producto con `POST /api/productos`. |
| Consultar | Lista las definiciones y consulta las rutas en **Endpoints**. | Lista productos o consulta uno por ID con `GET`. |
| Actualizar | Edita los campos de la fuente, guarda una versión y vuelve a compilar para publicar el cambio. | Actualiza un producto por ID con `PUT`. |
| Eliminar | Elimina un borrador sin publicar después de confirmar. | Elimina un producto por ID con `DELETE` y confirmación. |

### Cómo revisar la evidencia

1. En el **Compilador**, abre [Producto](examples/producto.rest), compílalo y revisa los **Tokens**, el **AST** y los **Artefactos**. Prueba también el [caso inválido](examples/tipo-invalido.rest) para ver el manejo de errores.
2. Abre Swagger desde **Endpoints**. Reproduce el [CRUD del GIF](#el-compilador-en-acción) y usa el ID que devuelve la creación para consultar, actualizar y confirmar el borrado.
3. En la versión local, descarga el proyecto generado desde **Artefactos** para revisar `Producto.cs`, `AppDbContext.cs` y `migration.sql`. Con el backend local iniciado, ejecuta `npm run test:integration` en un entorno de prueba con SQL Server y `sqlcmd`. La prueba escribe mediante HTTP y consulta el dato directamente en SQL Server.

## Usa el estudio

1. Abre **Cuenta** y verifica tu correo con el código de un solo uso.
2. Crea un recurso, pega el DSL y compílalo. Revisa sus tokens, AST y artefactos.
3. Abre **Datos** para crear y editar registros, o **Endpoints** para consultar OpenAPI.
4. Si vas a llamar a tu API desde otra aplicación, genera una clave en **Cuenta** y envíala en el encabezado `X-Api-Key`. Ahí también puedes revocar claves y cerrar sesiones.

La biblioteca de ejemplos trae modelos listos para convertir en borradores. Desde **Cuenta → Preferencias** puedes ajustar el editor y la animación del manual en este navegador.

## Límites de uso de la API

Las solicitudes se limitan por cuenta y tipo de operación. Las consultas que devuelven una colección completa tienen un cupo adicional. Para cargar solo lo necesario, pagina con `limit` y usa el último `id` recibido como `after` en la siguiente petición. La respuesta sigue siendo un arreglo ordenado por ID.

```bash
curl -i 'https://forja-eight-mu.vercel.app/backend/api/productos?limit=25' \
  -H "X-Api-Key: $FORJA_API_KEY"
```

Si recibes **429**, respeta `Retry-After` antes de enviar otra solicitud. Reduce la frecuencia de consultas repetidas y evita reenviar una escritura automáticamente si su resultado quedó sin confirmar. Swagger describe los parámetros de paginación y la respuesta de límite.

Si acabas de solicitar un código, usa ese mismo código mientras siga vigente. Cuenta te indica cuándo puedes pedir otro.

Si tu espacio alcanza su capacidad, revisa tus borradores y registros desde el Estudio. Guarda tu clave personal en las variables o secretos de tu aplicación y revócala desde **Cuenta** si deja de ser privada.

## Estructura del proyecto

| Ruta | Contenido |
| --- | --- |
| [`app/`](app/) | Interfaz web, estudio, manual, ejemplos y cuenta. |
| [`lib/`](lib/) | Cliente API, estado y utilidades del estudio. |
| [`backend/Forja.Api/`](backend/Forja.Api/) | Compilador, generación de proyectos y persistencia local en .NET. |
| [`backend/edge/`](backend/edge/) | Backend de la versión web y gestión de cuentas. |
| [`backend/Forja.Tests/`](backend/Forja.Tests/) | Pruebas automatizadas del backend local. |
| [`examples/`](examples/) | Recursos DSL de ejemplo y casos inválidos. |
| [`docs/`](docs/) | Gramática, arquitectura y recursos visuales. |
| [`scripts/`](scripts/) | Arranque local y pruebas de integración. |

## Desarrollo local

Requiere Node.js 24, el SDK de .NET 10 y una instancia de SQL Server. Configura la conexión de tu entorno antes de arrancar.

```bash
npm ci
dotnet tool restore
npm run dev
```

Abre [localhost:3000](http://localhost:3000/). La versión local genera proyectos C# con sus migraciones. Puedes descargar el proyecto generado desde **Artefactos**.

```bash
npm test
node --test backend/edge/accounts.test.mjs
npm run build
```

## Licencia

Forja se distribuye bajo la [licencia Apache 2.0](LICENSE).

## Integrantes del grupo

<p align="center">
  <img src="docs/assets/integrantes.png" width="800" alt="Integrantes del grupo Forja: Franklin Leon, Diego Herrera y Gil Ortiz." />
</p>
