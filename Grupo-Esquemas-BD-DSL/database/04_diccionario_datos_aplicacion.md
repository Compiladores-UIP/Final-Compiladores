# Diccionario de datos — CompiladorEsquemasBD

Esquemas EsquemaDSL, historial de compilaciones y tablas generadas

Tablas: 3 · Relaciones: 2 · Restricciones: 45 · Índices: 2

## EsquemasBD

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| Nombre | TEXTO(100) | NVARCHAR(100) | No | UNICO |  |  |
| Descripcion | TEXTO(500) | NVARCHAR(500) | Sí |  |  |  |
| Autor | TEXTO(100) | NVARCHAR(100) | Sí |  |  |  |
| CodigoFuente | TEXTO_LARGO | NVARCHAR(MAX) | No |  |  |  |
| Estado | TEXTO(20) | NVARCHAR(20) | No |  | "Sin compilar" | EN ("Sin compilar", "Exitosa", "Con advertencias", "Con errores") |
| FechaCreacion | FECHAHORA | DATETIME2 | No |  | AHORA |  |
| FechaModificacion | FECHAHORA | DATETIME2 | No |  | AHORA |  |
| UltimaCompilacion | FECHAHORA | DATETIME2 | Sí |  |  |  |

## Compilaciones

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| EsquemaBDId | ENTERO | INT | No | FK → EsquemasBD.Id |  |  |
| Fecha | FECHAHORA | DATETIME2 | No |  | AHORA |  |
| Exitosa | BOOLEANO | BIT | No |  |  |  |
| NombreBaseDatos | TEXTO(100) | NVARCHAR(100) | No |  |  |  |
| CantidadTokens | ENTERO | INT | No |  |  | >= 0 |
| CantidadErrores | ENTERO | INT | No |  |  | >= 0 |
| CantidadAdvertencias | ENTERO | INT | No |  |  | >= 0 |
| CantidadTablas | ENTERO | INT | No |  |  | >= 0 |
| CantidadRelaciones | ENTERO | INT | No |  |  | >= 0 |
| CantidadRestricciones | ENTERO | INT | No |  |  | >= 0 |
| CantidadIndices | ENTERO | INT | No |  |  | >= 0 |
| DuracionMs | REAL | FLOAT | No |  |  |  |
| EjecucionValidada | BOOLEANO | BIT | Sí |  |  |  |
| CodigoFuente | TEXTO_LARGO | NVARCHAR(MAX) | No |  |  |  |
| ScriptGenerado | TEXTO_LARGO | NVARCHAR(MAX) | Sí |  |  |  |
| MotorScript | TEXTO(20) | NVARCHAR(20) | Sí |  |  |  |
| Mensajes | TEXTO_LARGO | NVARCHAR(MAX) | Sí |  |  |  |

- Relación 1:N: EsquemasBD → Compilaciones por `EsquemaBDId`, al borrar: en cascada
- Índice `IX_Compilaciones_EsquemaBDId` (EsquemaBDId)

## TablasGeneradas

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| CompilacionId | ENTERO | INT | No | FK → Compilaciones.Id |  |  |
| Nombre | TEXTO(100) | NVARCHAR(100) | No |  |  |  |
| Columnas | ENTERO | INT | No |  |  | > 0 |
| LlavePrimaria | TEXTO(300) | NVARCHAR(300) | No |  |  |  |
| LlavesForaneas | ENTERO | INT | No |  |  | >= 0 |
| Restricciones | ENTERO | INT | No |  |  | >= 0 |
| Referencias | TEXTO(500) | NVARCHAR(500) | Sí |  |  |  |

- Relación 1:N: Compilaciones → TablasGeneradas por `CompilacionId`, al borrar: en cascada
- Índice `IX_TablasGeneradas_CompilacionId` (CompilacionId)

