# Diccionario de datos — Universidad

Facultades, profesores, cursos, estudiantes y matrículas

Tablas: 5 · Relaciones: 5 · Restricciones: 29 · Índices: 1

## Facultad

| Columna | Tipo | PostgreSQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Codigo | CARACTER(4) | CHAR(4) | No | PK |  |  |
| Nombre | TEXTO(100) | VARCHAR(100) | No | UNICO |  |  |

## Profesor

| Columna | Tipo | PostgreSQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INTEGER | No | PK, AUTOINCREMENTO |  |  |
| Nombre | TEXTO(100) | VARCHAR(100) | No |  |  |  |
| Correo | TEXTO(150) | VARCHAR(150) | No | UNICO |  |  |
| FacultadCodigo | CARACTER(4) | CHAR(4) | No | FK → Facultad.Codigo |  |  |

- Relación 1:N: Facultad → Profesor por `FacultadCodigo`

## Curso

| Columna | Tipo | PostgreSQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INTEGER | No | PK, AUTOINCREMENTO |  |  |
| Codigo | TEXTO(10) | VARCHAR(10) | No | UNICO |  |  |
| Nombre | TEXTO(120) | VARCHAR(120) | No |  |  |  |
| Creditos | ENTERO | INTEGER | No |  |  | ENTRE 1 Y 6 |
| Descripcion | TEXTO_LARGO | TEXT | Sí |  |  |  |
| ProfesorId | ENTERO | INTEGER | Sí | FK → Profesor.Id |  |  |
| PrerrequisitoId | ENTERO | INTEGER | Sí | FK → Curso.Id |  |  |

- Relación 1:N: Profesor → Curso por `ProfesorId`, al borrar: poner en NULL
- Relación 1:N: Curso → Curso por `PrerrequisitoId`

## Estudiante

| Columna | Tipo | PostgreSQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | UUID | UUID | No | PK |  |  |
| Carnet | TEXTO(12) | VARCHAR(12) | No | UNICO |  |  |
| Nombre | TEXTO(100) | VARCHAR(100) | No |  |  |  |
| FechaNacimiento | FECHA | DATE | No |  |  |  |
| Promedio | REAL | DOUBLE PRECISION | Sí |  |  | ENTRE 0 Y 100 |

## Matricula (tabla intermedia N:M)

| Columna | Tipo | PostgreSQL | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| EstudianteId | UUID | UUID | No | PK (compuesta), FK → Estudiante.Id |  |  |
| CursoId | ENTERO | INTEGER | No | PK (compuesta), FK → Curso.Id |  |  |
| Periodo | TEXTO(10) | VARCHAR(10) | No | PK (compuesta) |  |  |
| Nota | DECIMAL(5, 2) | NUMERIC(5, 2) | Sí |  |  | ENTRE 0 Y 100 |
| FechaMatricula | FECHAHORA | TIMESTAMP | No |  | AHORA |  |

- Relación 1:N: Estudiante → Matricula por `EstudianteId`, al borrar: en cascada
- Relación 1:N: Curso → Matricula por `CursoId`, al borrar: en cascada
- Índice `IX_Matricula_Periodo` (Periodo)

