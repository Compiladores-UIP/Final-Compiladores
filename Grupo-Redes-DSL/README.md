# Compilador para configuración de redes

Proyecto final de **Compiladores** — Universidad Interamericana de Panamá (UIP), 2026.

Traduce un lenguaje de red propio (DSL en español) a configuración **Cisco IOS** y **JSON**. Incluye análisis léxico, sintáctico y semántico, y una aplicación web ASP.NET Core MVC con inventario de equipos en **SQL Server** (CRUD), login con roles, historial de compilaciones y auditoría.

## Contenido

1. [Qué hace](#qué-hace)
2. [Arquitectura](#arquitectura)
3. [Estructura del repositorio](#estructura-del-repositorio)
4. [Requisitos](#requisitos)
5. [Instalación y ejecución](#instalación-y-ejecución)
6. [Usuarios y roles](#usuarios-y-roles)
7. [El lenguaje](#el-lenguaje)
8. [Ejemplo de entrada y salida](#ejemplo-de-entrada-y-salida)
9. [Validaciones semánticas](#validaciones-semánticas)
10. [Modelo de datos](#modelo-de-datos)
11. [Seguridad](#seguridad)
12. [Pruebas](#pruebas)
13. [Guía de uso de la aplicación](#guía-de-uso-de-la-aplicación)
14. [Limitaciones](#limitaciones)
15. [Autoría](#autoría)

## Qué hace

- **Compilador** (`CompiladorRedes.Core`): `Lexer` → `Parser` (genera el AST) → `SemanticAnalyzer` → generadores Cisco y JSON. Cada error indica su fase (léxica, sintáctica o semántica) y el número de línea.
- **Inventario (CRUD):** perfiles de red, equipos, interfaces y rutas estáticas, con validación en servidor y las mismas reglas del compilador.
- **Importación:** el código compilado sin errores puede importarse al inventario de un perfil, en una transacción (todo o nada).
- **Generación desde el inventario:** un equipo guardado se convierte otra vez en código del lenguaje, se compila y se guarda el resultado.
- **Historial:** cada compilación (exitosa o con errores) queda registrada con su código fuente, su salida y sus errores.
- **Auditoría:** las operaciones de escritura quedan registradas con usuario, fecha y detalle.

## Arquitectura

El compilador no depende de la web ni de la base de datos, y se prueba por separado.

```mermaid
flowchart LR
    N[Navegador] --> C[Controllers MVC]
    C --> S[Services<br/>DslBuilder, ConfigurationFactory]
    C --> K[CompiladorRedes.Core<br/>Lexer, Parser, Semántica, Generadores]
    S --> K
    C --> D[(SQL Server<br/>EF Core + Identity)]
```

| Capa | Responsabilidad | Dónde |
|---|---|---|
| Presentación | Vistas Razor, formularios y mensajes | `CompiladorRedes.Web/Views` |
| Aplicación | Controladores y servicios de orquestación | `Controllers`, `Services` |
| Dominio de compilación | Lexer, parser, AST, semántica, generadores | `CompiladorRedes.Core` |
| Persistencia | EF Core, migraciones, Identity | `Data`, `Migrations` |

## Estructura del repositorio

```
CompiladorRedes.slnx
CompiladorRedes.Core/        Compilador (sin dependencias web)
  Tokens.cs  Lexer.cs  Ast.cs  Parser.cs  Ipv4.cs  NetworkRules.cs
  SemanticAnalyzer.cs  CiscoGenerator.cs  JsonGenerator.cs  NetworkCompiler.cs
CompiladorRedes.Tests/       Pruebas xUnit del compilador
CompiladorRedes.Web/         Aplicación ASP.NET Core MVC
  Controllers/  Models/  Data/  Services/  Views/  Migrations/
docs/                        Gramática y casos de prueba
```

## Requisitos

- .NET SDK 10
- Docker Desktop (para SQL Server) o cualquier SQL Server accesible
- Git
- La herramienta de migraciones, solo si se quiere crear migraciones nuevas: `dotnet tool install --global dotnet-ef`

## Instalación y ejecución

**1. Clonar el repositorio**

```
git clone <URL del repositorio>
cd CompiladorRedes
```

**2. Levantar SQL Server con Docker.** Elija una contraseña propia de al menos 8 caracteres, con mayúsculas, minúsculas y números, y úsela también en el paso 3:

```
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=<su contraseña>" -p 1433:1433 --name sqlserver-compiladores -d mcr.microsoft.com/mssql/server:2022-latest
```

Las veces siguientes basta con `docker start sqlserver-compiladores`.

**3. Guardar la configuración en User Secrets.** Las credenciales no se guardan en el repositorio:

```
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=RedesCompiladorDB;User Id=sa;Password=<su contraseña>;TrustServerCertificate=True" --project CompiladorRedes.Web
dotnet user-secrets set "Seed:AdminEmail" "<correo del administrador>" --project CompiladorRedes.Web
dotnet user-secrets set "Seed:AdminPassword" "<contraseña del administrador>" --project CompiladorRedes.Web
```

La contraseña del administrador debe tener mayúscula, minúscula y número, mínimo 8 caracteres.

**4. Ejecutar las pruebas**

```
dotnet test
```

**5. Iniciar la aplicación**

```
dotnet run --project CompiladorRedes.Web
```

Al iniciar, la aplicación aplica las migraciones (crea la base `RedesCompiladorDB` y las tablas), crea los roles y registra al administrador. Abra la dirección que muestra la consola (por defecto `http://localhost:5170`).

Si la consola muestra "No se pudo inicializar la base de datos", compruebe que Docker y el contenedor estén encendidos (`docker ps`).

## Usuarios y roles

| Rol | Cómo se obtiene | Permisos |
|---|---|---|
| **Administrador** | Se crea al iniciar, con el correo y la contraseña de User Secrets | Todo: compilar, crear, editar, eliminar y ver la auditoría |
| **Operador** | Cualquier cuenta creada desde "Registrarse" | Compilar, crear y editar. No elimina ni ve la auditoría |

Todas las páginas, salvo el inicio y el login, exigen sesión iniciada.

## El lenguaje

Los equipos se describen con un lenguaje propio. Las palabras clave no distinguen mayúsculas de minúsculas, y los comentarios empiezan con `#`.

| Palabra | Uso |
|---|---|
| `EQUIPO` | Declara un router o switch y abre su bloque `{ }` |
| `PUERTO` | Declara una interfaz del equipo |
| `IP` | Dirección con prefijo de la interfaz (CIDR) |
| `DESCRIPCION` | Texto opcional entre comillas para la interfaz |
| `APAGADA` | Opcional: la interfaz queda en `shutdown` |
| `CAMINO` | Declara una ruta estática |
| `VIA` | Gateway (siguiente salto) de la ruta |

**Gramática (EBNF):**

```
programa = equipo { equipo } ;
equipo   = "EQUIPO" IDENT "{" { puerto | camino } "}" ;
puerto   = "PUERTO" IDENT "IP" CIDR [ "DESCRIPCION" CADENA ] [ "APAGADA" ] ;
camino   = "CAMINO" CIDR "VIA" IP ;
```

Los tokens y más casos de prueba están en [`docs/DSL_gramatica_y_casos.md`](docs/DSL_gramatica_y_casos.md).

## Ejemplo de entrada y salida

**Entrada**

```
EQUIPO R1 {
  PUERTO G0/0 IP 192.168.10.1/24 DESCRIPCION "LAN oficina"
  PUERTO G0/1 IP 10.0.0.1/30
  CAMINO 0.0.0.0/0 VIA 192.168.10.254
}
```

**Salida Cisco**

```
! ---- R1 ----
hostname R1
interface g0/0
 description LAN oficina
 ip address 192.168.10.1 255.255.255.0
 no shutdown
interface g0/1
 ip address 10.0.0.1 255.255.255.252
 no shutdown
ip route 0.0.0.0 0.0.0.0 192.168.10.254
```

**Salida JSON** (resumida)

```json
[
  {
    "hostname": "R1",
    "interfaces": [
      { "name": "G0/0", "ip": "192.168.10.1", "prefix": 24, "mask": "255.255.255.0", "description": "LAN oficina", "shutdown": false },
      { "name": "G0/1", "ip": "10.0.0.1", "prefix": 30, "mask": "255.255.255.252", "description": null, "shutdown": false }
    ],
    "routes": [
      { "network": "0.0.0.0", "prefix": 0, "mask": "0.0.0.0", "nextHop": "192.168.10.254" }
    ]
  }
]
```

**Ejemplo de error**

```
EQUIPO R9 {
  PUERTO G0/0 IP 192.168.10.300/24
}
```

```
[Semantico] Línea 2: “192.168.10.300” no es una dirección IPv4 válida (cuatro números de 0 a 255 separados por puntos)
```

## Validaciones semánticas

- IPv4 y CIDR válidos (cuatro números de 0 a 255; prefijo de /1 a /32 en interfaces).
- La dirección de red y la de broadcast no se pueden asignar a una interfaz.
- Interfaces con nombre repetido en un mismo equipo.
- Subredes de interfaces que se solapan en un mismo equipo.
- Ruta cuya red destino no es una dirección de red (por ejemplo `10.0.0.5/24`).
- Gateway no alcanzable: debe estar dentro de la subred de alguna interfaz del mismo equipo, y no puede ser la IP de una interfaz propia ni la dirección de red o de broadcast.
- Rutas y equipos duplicados.
- Nombres válidos de equipo e interfaz.

Los errores léxicos y sintácticos detienen la compilación en esa fase. Los semánticos se reportan todos juntos, ordenados por línea. Si hay errores, no se genera salida.

## Modelo de datos

```mermaid
erDiagram
    NetworkProfile ||--o{ Device : contiene
    Device ||--o{ InterfaceDefinition : tiene
    Device ||--o{ RouteDefinition : tiene
    Device |o--o{ GeneratedConfiguration : genera
    GeneratedConfiguration ||--o{ CompilationError : registra
```

| Entidad | Contenido |
|---|---|
| `NetworkProfile` | Perfil de red: nombre único y descripción |
| `Device` | Equipo del inventario; nombre único dentro del perfil |
| `InterfaceDefinition` | Interfaz con IP, prefijo, descripción y estado; nombre único dentro del equipo |
| `RouteDefinition` | Ruta estática con red destino, prefijo y gateway |
| `GeneratedConfiguration` | Historial: código fuente, salida Cisco y JSON, resultado, usuario y fecha |
| `CompilationError` | Fase, línea y mensaje de cada error de una compilación |
| `AuditLog` | Usuario, acción, entidad y detalle de cada escritura |

Integridad referencial: un perfil con equipos no se puede eliminar; al eliminar un equipo se eliminan sus interfaces y rutas, y su historial se conserva.

## Seguridad

- Autenticación con ASP.NET Core Identity y autorización por roles.
- Contraseñas con política (mínimo 8 caracteres, mayúscula, minúscula y número) y bloqueo temporal tras 5 intentos fallidos.
- Credenciales y cadena de conexión en User Secrets, nunca en el repositorio.
- Acceso a datos con Entity Framework Core (consultas parametrizadas).
- `[ValidateAntiForgeryToken]` en todos los formularios de escritura.
- Validación en servidor con las mismas reglas del compilador y control de campos recibidos (sin sobreescritura masiva).
- Importación al inventario en transacción.
- Errores de base de datos controlados: se registran en el log y el usuario ve un mensaje claro.
- Eliminación solo para el Administrador, con confirmación y registro en la auditoría.

## Pruebas

```
dotnet test
```

26 pruebas xUnit sobre el compilador, con casos válidos e inválidos:

- **Léxico:** tokens del ejemplo, comentarios, mayúsculas y minúsculas, carácter no permitido y cadena sin cerrar.
- **Sintaxis y AST:** construcción del árbol, llave sin cerrar, instrucción inválida, falta de `IP` y programa vacío.
- **Semántica:** IP inválida, dirección de red, broadcast, prefijo, interfaz duplicada, subredes solapadas, gateway no alcanzable, red destino inválida, equipo duplicado y varios errores a la vez.
- **Generación:** salida Cisco exacta, descripción y `shutdown`, varios equipos, JSON válido y ausencia de salida cuando hay errores.

## Guía de uso de la aplicación

1. Inicie sesión como administrador.
2. En **Perfiles**, cree un perfil de red.
3. En **Compilador**, escriba o pegue el código y pulse **Compilar**. Verá la salida Cisco y JSON, los tokens y el árbol (AST), o los errores con su línea.
4. Elija un perfil y pulse **Importar al inventario** para crear o actualizar los equipos.
5. En **Dispositivos**, abra un equipo para agregar, editar o eliminar sus interfaces y rutas, o pulse **Generar configuración**.
6. En **Historial**, consulte cada compilación con su código, salida y errores.
7. En **Auditoría** (solo Administrador), revise las operaciones de escritura.

## Limitaciones

- La salida cubre interfaces y rutas estáticas; no incluye VLAN ni protocolos de enrutamiento dinámico.
- La configuración Cisco se genera como texto; no se aplica a ningún equipo.
- No hay salida YAML.

## Autoría

Daniela Insturaín
Aaron Fehrenbach
Eurys Rodriguez
