# Diccionario de datos — Empresa

Departamentos, empleados, proyectos y asignaciones

Tablas: 4 · Relaciones: 6 · Restricciones: 29 · Índices: 1

## Departamento

| Columna | Tipo | MySQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| Nombre | TEXTO(80) | VARCHAR(80) | No | UNICO |  |  |
| Presupuesto | DECIMAL(14, 2) | DECIMAL(14, 2) | Sí |  | 0 | >= 0 |
| JefeId | ENTERO | INT | Sí | FK → Empleado.Id |  |  |

- Relación 1:N: Empleado → Departamento por `JefeId`, al borrar: poner en NULL

## Empleado

| Columna | Tipo | MySQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| Cedula | TEXTO(20) | VARCHAR(20) | No | UNICO |  |  |
| Nombre | TEXTO(100) | VARCHAR(100) | No |  |  |  |
| Salario | DECIMAL(10, 2) | DECIMAL(10, 2) | No |  |  | > 0 |
| FechaIngreso | FECHA | DATE | No |  |  |  |
| DepartamentoId | ENTERO | INT | No | FK → Departamento.Id |  |  |
| SupervisorId | ENTERO | INT | Sí | FK → Empleado.Id |  |  |

- Relación 1:N: Departamento → Empleado por `DepartamentoId`, al borrar: restringir
- Relación 1:N: Empleado → Empleado por `SupervisorId`
- Índice `IX_Empleado_Nombre` (Nombre)

## Proyecto

| Columna | Tipo | MySQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO_LARGO | BIGINT | No | PK, AUTOINCREMENTO |  |  |
| Nombre | TEXTO(120) | VARCHAR(120) | No |  |  |  |
| Estado | TEXTO(12) | VARCHAR(12) | No |  | "PLANIFICADO" | EN ("PLANIFICADO", "EN_CURSO", "CERRADO") |
| DepartamentoId | ENTERO | INT | No | FK → Departamento.Id |  |  |

- Relación 1:N: Departamento → Proyecto por `DepartamentoId`

## Asignacion (tabla intermedia N:M)

| Columna | Tipo | MySQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| EmpleadoId | ENTERO | INT | No | PK (compuesta), FK → Empleado.Id |  |  |
| ProyectoId | ENTERO_LARGO | BIGINT | No | PK (compuesta), FK → Proyecto.Id |  |  |
| Horas | ENTERO | INT | No |  | 0 | ENTRE 0 Y 60 |

- Relación 1:N: Empleado → Asignacion por `EmpleadoId`, al borrar: en cascada
- Relación 1:N: Proyecto → Asignacion por `ProyectoId`, al borrar: en cascada

