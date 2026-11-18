# Generador de modelos MVC desde DSL

**Universidad Interamericana de Panamá · Compiladores · Grupo 5**  
Alonso Pinzón, Miguel Mes, Carlos Contreras y Abel Gallardo

MVC-DSL convierte un esquema de datos escrito en un lenguaje específico de dominio (DSL) en una aplicación web Python que puede instalarse y ejecutarse por separado. La salida contiene modelos SQLAlchemy, controladores Flask, formularios, vistas Jinja y una migración inicial de Alembic. La demostración principal declara `Autor` y `Libro`. El ejemplo de inventario usa el mismo compilador para generar `Categoria` y `Producto`.

El proyecto tiene tres partes. El **compilador** analiza la fuente y genera archivos. El **catálogo** guarda definiciones, versiones y resultados de compilación. La **aplicación generada** administra los datos de las entidades declaradas en el DSL.

```text
fuente → lexer → tokens → parser → AST → símbolos y semántica → IR
                                                               ↓
                                      modelos + formularios + controladores + vistas
                                                               ↓
                                           Alembic → aplicación Flask → CRUD
```

## Estructura

| Ruta | Contenido |
| --- | --- |
| `src/mvc_dsl/` | Núcleo independiente de Flask y SQL, CLI y plantillas de generación |
| `src/catalogo/` | Aplicación web, servicios, persistencia, autenticación e historial |
| `ejemplos/entrada/` y `ejemplos/salida/` | Fuentes válidas e inválidas y aplicaciones compiladas de biblioteca e inventario |
| `migrations_catalogo/` y `db/` | Migración del catálogo, aprovisionamiento, DDL offline y consultas para SQL Server |
| `tests/` | Pruebas del lenguaje, generador, catálogo, CRUD y seguridad |
| `docs/` | Gramática, informe técnico, evidencia de las pruebas y matriz de aceptación |

## El lenguaje y las fases del compilador

Cada archivo `.mvcdsl` declara entidades con una clave primaria `id: ENTERO PK AUTO` y campos que pueden ser obligatorios, únicos o claves foráneas. Los tipos disponibles son `ENTERO`, `TEXTO(n)`, `DECIMAL(p,s)`, `BOOLEANO` y `FECHA`. Esta versión admite relaciones 1:N y genera un esquema inicial para una base vacía. La [gramática](docs/GRAMATICA.md) detalla las reglas y los límites de cada tipo.

```text
PROYECTO biblioteca {
  ENTIDAD Autor {
    id: ENTERO PK AUTO;
    nombre: TEXTO(120) REQUERIDO;
    correo: TEXTO(160) REQUERIDO UNICO;
  }
  ENTIDAD Libro {
    id: ENTERO PK AUTO;
    titulo: TEXTO(180) REQUERIDO;
    autor_id: ENTERO REQUERIDO FK Autor.id;
  }
  RELACION Autor 1:N Libro POR autor_id;
}
```

El ejemplo completo está en [biblioteca.mvcdsl](ejemplos/entrada/biblioteca.mvcdsl).

1. **Análisis léxico y sintáctico.** El lexer reconoce tokens con línea, columna y posición en la fuente. Un parser descendente construye el árbol de sintaxis abstracta (AST).
2. **Validación semántica.** Una primera pasada registra entidades y campos en la tabla de símbolos. La segunda comprueba nombres, tipos, restricciones, PK, FK y relaciones. La representación intermedia (IR) resuelve las referencias y ordena las tablas para que la migración cree primero las entidades referenciadas.
3. **Generación.** El compilador renderiza las plantillas desde la IR y publica la aplicación completa en un directorio nuevo. El manifiesto contiene rutas, tamaños y hashes SHA-256. Una fuente inválida devuelve diagnósticos con ubicación y no publica la aplicación.

### Catálogo y aplicación generada

En el **catálogo** se puede crear una definición, editarla para guardar una nueva versión, compilar una versión concreta y consultar su AST, IR, diagnósticos y archivos. Las definiciones con historial se conservan. Un administrador puede eliminar un borrador que todavía no tenga compilaciones.

En **biblioteca**, ambas entidades tienen alta, listado, detalle, edición y borrado con confirmación. El selector de autor se alimenta de la base, y la clave foránea bloquea el borrado de un autor que tenga libros. El rol Operador puede consultar, crear y editar. El rol Administrador también puede borrar conforme a las restricciones del esquema. Ambas aplicaciones usan contraseñas con hash, sesión autenticada, CSRF y validación en el servidor.

## Instalar y compilar

Ejecuta los comandos desde la carpeta del proyecto, `Grupo-5-MVC-DSL`. Usa Windows x64 con Python 3.12, PowerShell y las dependencias fijadas. Para la verificación SQL instala Microsoft ODBC Driver 18 x64 y prepara una instancia SQL Server de demostración. Para Visual Studio agrega la carga de trabajo **Desarrollo de Python**. Las pruebas rápidas usan SQLite en archivos temporales con claves foráneas habilitadas.

```powershell
py -3.12 -m venv .venv
$python = (Resolve-Path .\.venv\Scripts\python.exe).Path
& $python -m pip install -r requirements-dev.txt
& $python -m pip install --no-build-isolation --no-deps -e .
& $python -m pip check
& $python -m mvc_dsl inspeccionar ejemplos/entrada/biblioteca.mvcdsl --json
& $python -m mvc_dsl compilar ejemplos/entrada/biblioteca.mvcdsl --output build/demo
& $python -m mvc_dsl compilar ejemplos/entrada/inventario.mvcdsl --output build/inventario
& $python -m mvc_dsl compilar ejemplos/entrada/invalido_semantico.mvcdsl --output build/rechazado
$LASTEXITCODE
```

`inspeccionar` muestra la fuente, los tokens y cada fase alcanzada. `--json` emite un documento JSON con fuente, tokens, AST, símbolos, IR y diagnósticos. `compilar` valida antes de publicar y requiere un destino nuevo. La compilación inválida anterior retorna `1` y deja el destino ausente. Los códigos son `0` para éxito, `1` para DSL inválido y `2` para uso, lectura o fallo de generación.

Si `pip install -e .` falla en una terminal administrada con `invalid variable` y la ruta temporal contiene llaves, usa un directorio temporal dentro de la copia de trabajo y repite ese comando.

```powershell
$temporalesProyecto = (New-Item -ItemType Directory -Force build/temporales).FullName
$env:TEMP = $temporalesProyecto
$env:TMP = $temporalesProyecto
& $python -m pip install --no-build-isolation --no-deps -e .
```

## Demostración local con SQLite

Después de instalar y compilar la biblioteca, ejecuta este bloque en PowerShell. Se crean bases locales de demostración y cuentas de administrador. Cada comando de alta solicita la contraseña.

```powershell
$datos = (New-Item -ItemType Directory -Force build/demo_sqlite).FullName.Replace([char]92, [char]47)
$env:CATALOGO_DATABASE_URL = "sqlite:///$datos/catalogo.sqlite"
$env:MVC_DATABASE_URL = "sqlite:///$datos/biblioteca.sqlite"
$env:CATALOGO_SECRET_KEY = & $python -c 'import secrets; print(secrets.token_hex(32))'
$env:MVC_SECRET_KEY = & $python -c 'import secrets; print(secrets.token_hex(32))'
Remove-Item Env:CATALOGO_MIGRATION_DATABASE_URL,Env:MVC_MIGRATION_DATABASE_URL -ErrorAction SilentlyContinue

& $python -m alembic -c alembic_catalogo.ini upgrade head
& $python -m flask --app catalogo:create_app crear-usuario --usuario admin_demo --rol Administrador
Push-Location build/demo
& $python -m alembic upgrade head
& $python -m flask --app app_mvc:create_app usuario-crear admin_demo --rol administrador
Pop-Location
```

Arranca los servicios con los comandos del paso 6 de [SQL Server de demostración](#sql-server-de-demostración). Si abres otra terminal, define allí las mismas variables de conexión y el secreto de la aplicación que vas a ejecutar. Abre el [catálogo](http://127.0.0.1:5000) y la [biblioteca](http://127.0.0.1:5001) para iniciar sesión.

## SQL Server de demostración

1. Abre una instancia SQL Server exclusiva de demostración. Si usas Docker Desktop en modo contenedores Linux, la [guía oficial de SQL Server en Docker](https://learn.microsoft.com/en-us/sql/linux/quickstart-install-connect-docker) describe el arranque del contenedor Developer. Para la demo local enlaza el puerto a `127.0.0.1`, por ejemplo `-p 127.0.0.1:1433:1433`. Verifica el controlador con `& $python -c "import pyodbc; print(pyodbc.drivers())"`. Descarga ODBC desde [Microsoft Learn](https://learn.microsoft.com/en-us/sql/connect/odbc/download-odbc-driver-for-sql-server).
2. Ejecuta `db/aprovisionar_demo.sql` en SSMS como aprovisionador. Crea un login de migración y uno de ejecución por aplicación, cada uno mapeado solamente a su base y con esquema predeterminado `dbo`. Da `db_owner` al migrador de cada base de demostración. En las bases `mvc_dsl_test_catalogo` y `mvc_dsl_test_mvc` usa usuarios de prueba con permisos para crear y eliminar las tablas de las migraciones. Ejecuta las pruebas solamente sobre bases de prueba vacías.
3. Define las variables de `.env.example` en la terminal. Usa un gestor de secretos o este ejemplo de PowerShell 7 para construir las URL sin mostrar la contraseña. En una instancia local con certificado autofirmado, usa `TrustServerCertificate=yes` solo para esa demo. Con certificado confiable, usa un nombre de servidor que coincida con el certificado y conserva `no`. Si el controlador instalado es el 17, ajusta el valor de `driver` a `ODBC+Driver+17+for+SQL+Server`.

```powershell
function Leer-UrlDemo([string]$Base, [string]$Uso) {
    $servidor = Read-Host "Servidor y puerto para $Base (ej. localhost:1433)"
    $login = [Uri]::EscapeDataString((Read-Host "Login para $Uso en $Base"))
    $secreto = [Uri]::EscapeDataString((Read-Host "Contraseña" -MaskInput))
    "mssql+pyodbc://${login}:${secreto}@${servidor}/${Base}?driver=ODBC+Driver+18+for+SQL+Server&Encrypt=yes&TrustServerCertificate=no"
}
$env:CATALOGO_DATABASE_URL = Leer-UrlDemo 'mvc_dsl_catalogo' 'ejecución'
$env:CATALOGO_MIGRATION_DATABASE_URL = Leer-UrlDemo 'mvc_dsl_catalogo' 'migraciones'
$env:MVC_DATABASE_URL = Leer-UrlDemo 'mvc_dsl_biblioteca' 'ejecución'
$env:MVC_MIGRATION_DATABASE_URL = Leer-UrlDemo 'mvc_dsl_biblioteca' 'migraciones'
$env:CATALOGO_SECRET_KEY = & $python -c 'import secrets; print(secrets.token_hex(32))'
$env:MVC_SECRET_KEY = & $python -c 'import secrets; print(secrets.token_hex(32))'
$env:CATALOGO_ARTIFACT_ROOT = (New-Item -ItemType Directory -Force instance/compilaciones).FullName
```

4. Aplica las migraciones. El catálogo se migra desde la raíz. La app se migra desde el directorio de salida recién compilado. Antes de crear los usuarios web, ejecuta `db/permisos_demo.sql` en SSMS y agrega cada usuario de ejecución al rol `mvc_runtime` de su base siguiendo el comentario del script.

```powershell
& $python -m alembic -c alembic_catalogo.ini upgrade head
& $python -m alembic -c alembic_catalogo.ini current
Push-Location build/demo
& $python -m alembic upgrade head
& $python -m alembic current
Pop-Location
```

5. Crea las cuentas de cada aplicación con el comando administrativo. Las contraseñas se ingresan mediante una solicitud oculta. Usa cuentas y claves distintas para la sesión de cada aplicación.

```powershell
& $python -m flask --app catalogo:create_app crear-usuario --usuario admin_demo --rol Administrador
& $python -m flask --app catalogo:create_app crear-usuario --usuario operador_demo --rol Operador
Push-Location build/demo
& $python -m flask --app app_mvc:create_app usuario-crear admin_demo --rol administrador
& $python -m flask --app app_mvc:create_app usuario-crear operador_demo --rol operador
Pop-Location
```

6. Inicia el catálogo en `127.0.0.1:5000` y la app en `127.0.0.1:5001`. Ejecuta cada comando en una terminal con las variables de su aplicación. También puedes abrir la app directamente desde `ejemplos/salida/biblioteca` con su `requirements.txt`, su entorno virtual y una base de demo vacía.

```powershell
# Terminal del catálogo, desde Grupo-5-MVC-DSL
& $python -m flask --app catalogo:create_app run --port 5000
# Terminal de la aplicación generada, desde build/demo
& $python -m flask --app app_mvc:create_app run --port 5001
```

7. Crea un autor y un libro, edita ambos y comprueba sus listados y detalles. Confirma el borrado del autor y verifica el conflicto mientras tenga libros. Elimina primero el libro y luego el autor. Conserva otro par relacionado, reinicia la app y vuelve a consultar. Ejecuta `db/verificar_biblioteca.sql` y `db/verificar_catalogo.sql` en SSMS con una cuenta de verificación. Guarda la versión del motor, la revisión de Alembic, la FK y el `JOIN` en la evidencia final. Para probar inventario, usa una tercera base de demostración vacía.

Las migraciones Python son la fuente de esquema. Los scripts SQL offline de `db/` se obtienen con los mismos comandos `upgrade head --sql` y una URL de dialecto `mssql+pyodbc://`. Para consultar la sintaxis y las opciones de conexión, usa [SQLAlchemy para SQL Server](https://docs.sqlalchemy.org/en/20/dialects/mssql.html) y el [tutorial de Alembic](https://alembic.sqlalchemy.org/en/latest/tutorial.html).

### Diagnóstico de instalación

| Síntoma | Comprobación |
| --- | --- |
| Driver ausente o `IM002` | Revisa `pyodbc.drivers()`, arquitectura x64 y el nombre exacto del driver en la URL |
| Conexión fallida | Comprueba instancia, puerto y cifrado. Valida el certificado o la configuración local de demo y revisa el login y su mapeo a la base |
| Tablas ausentes | Ejecuta `alembic current` con el archivo de configuración y URL de migración correspondientes, luego `upgrade head` |
| Inicio sin configuración | Define las URL y secretos en la terminal que inicia cada proceso. `.env.example` documenta los nombres y los marcadores |
| Destino generado existente | Elige una ruta nueva y compara ambos manifiestos si estás comprobando determinismo |

## Pruebas

```powershell
# Verificación rápida, sin servicio SQL Server
& $python -m pytest -q -m 'not sqlserver'
# Suite completa. El perfil SQL Server queda omitido si faltan sus URL
& $python -m pytest -q -rs
# Perfil SQL Server, con bases vacías creadas por el script de demo
$env:TEST_CATALOGO_DATABASE_URL = Leer-UrlDemo 'mvc_dsl_test_catalogo' 'pruebas'
$env:TEST_MVC_DATABASE_URL = Leer-UrlDemo 'mvc_dsl_test_mvc' 'pruebas'
& $python -m pytest -v -s -m sqlserver
```

Pasaron **80 pruebas** en el entorno de referencia. Los análisis del compilador se verificaron sin base y el catálogo y CRUD se probaron con **SQLite 3.53.1**. Se exportó DDL para SQL Server con Alembic en modo offline. Quedan pendientes los cuatro casos que requieren una instancia SQL Server, documentados en el [registro de pruebas](docs/evidencias/E10_pytest.txt).

## Visual Studio y equivalencia de entrega

Abre `Grupo5_MvcDsl.sln` con la carga de trabajo **Desarrollo de Python**. En **Entornos de Python** agrega el entorno existente `.venv\Scripts\python.exe` y actívalo para el proyecto. Selecciona `Grupo5_MvcDsl` como proyecto de inicio. Inicia el IDE desde una terminal con la configuración del catálogo ya migrado. Pulsa **F5** o **Ctrl+F5** y abre `http://127.0.0.1:5000`. El archivo `iniciar_catalogo.py` es el punto de inicio y también se puede ejecutar con `& $python iniciar_catalogo.py`.

La solución contiene un `.pyproj` con rutas relativas y el código Python real. Cumple el propósito de identificación y arranque del proyecto que la guía expresa con `.csproj`. La aceptación formal de esta equivalencia corresponde al docente. Consulta la [documentación oficial de proyectos Python en Visual Studio](https://learn.microsoft.com/en-us/visualstudio/python/managing-python-projects-in-visual-studio?view=vs-2022).

## Documentación y resultados

- [Gramática](docs/GRAMATICA.md), [matriz de aceptación](docs/MATRIZ_ACEPTACION.md) y [estado por fases](docs/ESTADO_PROYECTO.md)
- [Informe técnico](docs/Informe_Tecnico_Grupo5_MVC_DSL.pdf) con diagramas y [evidencias de ejecución](docs/evidencias/README.md)
