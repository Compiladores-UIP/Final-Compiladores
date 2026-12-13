# Compilador de esquemas de base de datos (EsquemaDSL)

Proyecto Final de **Compiladores** · Universidad Interamericana de Panamá
**Estudiantes:** Ana Vallarino y Joshimar Osorio · **Profesor:** Ricardo Wong · Diciembre 2026
**Proyecto 3 de la guía — Compilador de esquemas de base de datos: generar scripts SQL, tablas, llaves, relaciones y restricciones**

EsquemaDSL es un lenguaje de dominio específico para describir una base de datos: tablas, columnas, tipos,
llaves primarias y foráneas, relaciones, restricciones e índices. El compilador lo procesa en cuatro fases y genera
**scripts SQL ejecutables para SQL Server, MySQL, PostgreSQL y SQLite**, el **diagrama entidad-relación** (Mermaid)
y el **diccionario de datos**. Después ejecuta el script en SQLite para comprobar que las tablas, llaves y
restricciones realmente se crean. Una aplicación web con **CRUD** administra los esquemas y guarda el historial
de compilaciones en base de datos.

```
Lenguaje fuente → Análisis léxico → Análisis sintáctico → AST → Análisis semántico → Generación → Ejecución
   (.esq)            tokens            parser LL(1)                tabla de símbolos      SQL x 4,     script SQLite
                                                                   + modelo intermedio    diagrama ER  en memoria
```

![Fases de la compilación](docs/capturas/08_fases.png)

## Ejemplo

```
BASEDATOS Biblioteca {
    DESCRIPCION "Control de libros y préstamos de una biblioteca"
    MOTOR SQLSERVER
}

TABLA Autor {
    Id: ENTERO PK AUTOINCREMENTO
    Nombre: TEXTO(100) NO_NULO
}

TABLA Libro {
    Id: ENTERO PK AUTOINCREMENTO
    Isbn: CARACTER(13) NO_NULO UNICO
    Titulo: TEXTO(150) NO_NULO
    Precio: DECIMAL(10, 2) NO_NULO DEFECTO 0 VERIFICAR(>= 0)
    AutorId: ENTERO NO_NULO FK(Autor.Id) EN_BORRAR RESTRINGIR
}

INDICE IX_Libro_Titulo EN Libro(Titulo)
```

Genera la carpeta `Biblioteca_scripts/` con `sqlserver.sql`, `mysql.sql`, `postgresql.sql`, `sqlite.sql`,
`diagrama_er.mmd`, `diccionario_datos.md` y `README.md`. Fragmento de la salida para SQL Server:

```sql
IF OBJECT_ID(N'dbo.Libro', N'U') IS NULL
CREATE TABLE dbo.[Libro] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Isbn] NCHAR(13) NOT NULL,
    [Titulo] NVARCHAR(150) NOT NULL,
    [Precio] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Libro_Precio] DEFAULT (0),
    [AutorId] INT NOT NULL,
    CONSTRAINT [PK_Libro] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Libro_Isbn] UNIQUE ([Isbn]),
    CONSTRAINT [CK_Libro_Precio] CHECK ([Precio] >= 0)
);
...
IF OBJECT_ID(N'dbo.FK_Libro_Autor_AutorId', N'F') IS NULL
    ALTER TABLE dbo.[Libro] ADD CONSTRAINT [FK_Libro_Autor_AutorId]
        FOREIGN KEY ([AutorId]) REFERENCES [Autor] ([Id]) ON DELETE NO ACTION;
```

## Cómo ejecutar

**Requisitos:** Visual Studio 2022 (17.8+) con la carga de trabajo *Desarrollo de ASP.NET y web*, o el SDK de .NET 8.
La primera vez se necesita Internet para restaurar los paquetes NuGet.

1. Abrir `CompiladorEsquemasBD.sln`.
2. Proyecto de inicio: **CompiladorEsquemasBD.Web** → **F5** → `http://localhost:5100`.
   La base de datos SQLite se crea sola y se cargan 5 esquemas de ejemplo (uno con errores intencionales).
3. Pruebas: **Prueba → Explorador de pruebas → Ejecutar todas** (135 pruebas).

Desde la terminal:

```bash
dotnet run --project src/CompiladorEsquemasBD.Web      # aplicación web
dotnet test                                            # pruebas xUnit

# compilador por consola: tokens, AST, tabla de símbolos y scripts generados
dotnet run --project src/CompiladorEsquemasBD.Cli -- ejemplos/validos/02_biblioteca.esq --todo --sql mysql -o salida
```

**SQL Server para la aplicación:** en `src/CompiladorEsquemasBD.Web/appsettings.json` cambiar `"Proveedor": "Sqlite"`
por `"SqlServer"` (la cadena usa LocalDB). Los scripts de la base de la aplicación están en `database/`.

**Probar un script generado:** abrir `ejemplos/salidas/02_biblioteca/Biblioteca_scripts/sqlserver.sql` en SSMS
y ejecutarlo, o `mysql < mysql.sql`, `psql -d biblioteca -f postgresql.sql`, `sqlite3 biblioteca.db < sqlite.sql`.

## Publicar la aplicación web

- **Azure App Service (recomendado con Visual Studio):** clic derecho en `CompiladorEsquemasBD.Web` → **Publicar** →
  **Azure** → **Azure App Service** → crear una aplicación con el plan gratuito (Free/F1) → **Publicar**.
  La base SQLite se crea sola en el servidor.
- **Render (con Docker):** subir el repositorio a GitHub → en Render, **New → Web Service** → elegir el repositorio →
  *Language*: **Docker** → plan **Free** → **Deploy**. Usa el `Dockerfile` de la raíz. En el plan gratuito el servicio
  se duerme tras 15 minutos sin visitas y la base SQLite se reinicia (vuelven a cargarse los 5 esquemas de ejemplo).

## Estructura del repositorio

```
CompiladorEsquemasBD/
├── CompiladorEsquemasBD.sln
├── Dockerfile                          publicación con Docker (Render, Railway, Fly.io)
├── src/
│   ├── CompiladorEsquemasBD.Core/      compilador (sin dependencias externas)
│   │   ├── Lexico/                     AnalizadorLexico, Token, PalabrasReservadas
│   │   ├── Sintactico/                 AnalizadorSintactico (descendente recursivo LL(1))
│   │   ├── AST/                        nodos del árbol e impresor
│   │   ├── Semantico/                  AnalizadorSemantico, TablaSimbolos, TiposDsl
│   │   ├── Modelo/                     ModeloEsquema (representación intermedia), Nombres
│   │   ├── Generacion/                 generadores SQL (4 motores), diagrama ER y diccionario
│   │   └── Errores/                    Diagnostico, ListaDiagnosticos, CatalogoErrores
│   ├── CompiladorEsquemasBD.Web/       ASP.NET Core MVC: editor, CRUD, historial y ejecución SQLite
│   └── CompiladorEsquemasBD.Cli/       compilador por consola (esqc)
├── tests/CompiladorEsquemasBD.Tests/   135 pruebas xUnit
├── database/                           base de datos de la aplicación (escrita en EsquemaDSL) y CRUD
├── ejemplos/
│   ├── validos/                        4 esquemas correctos (.esq)
│   ├── invalidos/                      11 esquemas con errores (línea "// ESPERADO: códigos")
│   └── salidas/                        scripts generados a partir de los válidos
└── docs/
    ├── Documentacion_Tecnica.pdf       documentación técnica (también en .docx)
    ├── Gramatica_EBNF.md
    ├── Guion_Video_Sustentacion.md
    ├── diagramas/                      arquitectura, flujo, autómata, AST y modelos ER
    └── capturas/                       capturas de la aplicación
```

## El lenguaje en resumen

| Elemento | Sintaxis |
|---|---|
| Base de datos | `BASEDATOS Nombre { DESCRIPCION "..." MOTOR SQLSERVER \| MYSQL \| POSTGRESQL \| SQLITE }` |
| Tabla | `TABLA Nombre { Columna: TIPO restricciones ...  PK(a, b)  UNICO(a, b) }` |
| Tipos | `ENTERO` `ENTERO_LARGO` `DECIMAL(p, s)` `REAL` `TEXTO(n)` `TEXTO_LARGO` `CARACTER(n)` `BOOLEANO` `FECHA` `FECHAHORA` `UUID` |
| Restricciones | `PK` `FK` `FK(Tabla)` `FK(Tabla.Columna)` `UNICO` `NO_NULO` `NULO` `AUTOINCREMENTO` `DEFECTO valor` `VERIFICAR(condición)` |
| Acciones referenciales | `EN_BORRAR` / `EN_ACTUALIZAR` + `CASCADA` \| `RESTRINGIR` \| `NULO` |
| Condiciones | `VERIFICAR(>= 0)` · `VERIFICAR(ENTRE 1 Y 10)` · `VERIFICAR(EN ("A", "B"))` |
| Índices | `INDICE Nombre EN Tabla(col1, col2) [UNICO]` |
| Comentarios | `// línea` y `/* bloque */` |

Gramática completa: [docs/Gramatica_EBNF.md](docs/Gramatica_EBNF.md).

## Lo que valida el compilador

- Tablas, columnas e índices duplicados; tipos desconocidos (con sugerencia: `VARCHAR` → `TEXTO`).
- Cada tabla con exactamente una llave primaria, de un tipo que la admita; `AUTOINCREMENTO` solo en PK entera única.
- Llaves foráneas: tabla y columna existentes, destino PK o UNICO, tipos compatibles; se infieren de `<Tabla>Id`.
- Restricciones contradictorias (`NULO` con `NO_NULO`), `DEFECTO` y `VERIFICAR` compatibles con el tipo,
  rangos `ENTRE` invertidos, acciones `EN_BORRAR` sin FK, `EN_BORRAR NULO` sobre columna `NO_NULO`.
- Orden de creación por dependencias (algoritmo de Kahn) y detección de relaciones circulares.

## Manejo de errores

51 códigos de diagnóstico (LEX, SIN, SEM, ADV, GEN) con línea, columna y sugerencia de corrección.
El análisis sintáctico se recupera en modo pánico para reportar varios errores en una sola compilación;
el semántico solo corre sobre un AST válido y la generación solo si no hay errores.

```
[SEM008] Error semántico en línea 10, columna 23: La tabla 'Clientes' referenciada por la columna 'ClienteId' no existe. → ¿Quiso decir 'Cliente'?
[SEM010] Error semántico en línea 12, columna 20: La llave foránea 'ClienteCodigo' es TEXTO(10) pero 'Cliente.Id' es ENTERO. → Declárela como ClienteCodigo: ENTERO FK(Cliente)
```

## Validación de los scripts generados

Los scripts de los 4 ejemplos se ejecutaron dos veces seguidas (son idempotentes) en **PostgreSQL 16**,
**MariaDB 10.11** y **SQLite 3**, y se probaron las restricciones con inserciones válidas e inválidas
(CHECK, UNIQUE, NOT NULL, FK, DEFAULT, ON DELETE CASCADE y RESTRICT). El script de SQL Server sigue la sintaxis
T-SQL (lotes `GO`, `IDENTITY`, `IF OBJECT_ID`) y debe ejecutarse en SSMS o `sqlcmd`.

## CRUD y base de datos de la aplicación

La base de la aplicación está escrita en EsquemaDSL (`database/esquema_aplicacion.esq`) y sus scripts
`database/01_crear_bd_*.sql` los generó el mismo compilador.

| Tabla | Contenido |
|---|---|
| `EsquemasBD` | Esquemas guardados (crear, listar, buscar, filtrar, editar, eliminar, compilar) |
| `Compilaciones` | Historial: resultado, métricas, copia del código, script generado y diagnósticos |
| `TablasGeneradas` | Tablas producidas por cada compilación exitosa, con sus llaves y referencias |

## Tecnologías

C# 12 · .NET 8 · ASP.NET Core MVC · Entity Framework Core 8 (SQLite / SQL Server) · Microsoft.Data.Sqlite ·
xUnit · Bootstrap 5 · highlight.js · Mermaid.
