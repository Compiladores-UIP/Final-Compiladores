# Diccionario de datos — MiBaseDatos

Tablas: 2 · Relaciones: 1 · Restricciones: 4 · Índices: 0

## Usuario

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK |  |  |
| Nombre | TEXTO(255) | NVARCHAR(255) | Sí |  |  |  |
| Email | TEXTO(255) | NVARCHAR(255) | Sí | UNICO |  |  |
| RolId | ENTERO | INT | Sí | FK → Rol.Id |  |  |

- Relación 1:N: Rol → Usuario por `RolId`

## Rol

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK |  |  |
| Nombre | TEXTO(255) | NVARCHAR(255) | Sí |  |  |  |

