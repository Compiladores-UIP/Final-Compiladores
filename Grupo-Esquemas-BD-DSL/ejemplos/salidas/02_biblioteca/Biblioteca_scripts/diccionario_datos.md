# Diccionario de datos — Biblioteca

Control de libros y préstamos de una biblioteca

Tablas: 5 · Relaciones: 4 · Restricciones: 38 · Índices: 2

## Autor

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| Nombre | TEXTO(100) | NVARCHAR(100) | No |  |  |  |
| Pais | TEXTO(60) | NVARCHAR(60) | Sí |  |  |  |

## Categoria

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| Nombre | TEXTO(60) | NVARCHAR(60) | No | UNICO |  |  |

## Libro

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| Isbn | CARACTER(13) | NCHAR(13) | No | UNICO |  |  |
| Titulo | TEXTO(150) | NVARCHAR(150) | No |  |  |  |
| Anio | ENTERO | INT | Sí |  |  | ENTRE 1450 Y 2100 |
| Precio | DECIMAL(10, 2) | DECIMAL(10, 2) | No |  | 0 | >= 0 |
| Ejemplares | ENTERO | INT | No |  | 1 | >= 0 |
| AutorId | ENTERO | INT | No | FK → Autor.Id |  |  |
| CategoriaId | ENTERO | INT | Sí | FK → Categoria.Id |  |  |

- Relación 1:N: Autor → Libro por `AutorId`, al borrar: restringir
- Relación 1:N: Categoria → Libro por `CategoriaId`, al borrar: poner en NULL
- Índice `IX_Libro_Titulo` (Titulo)

## Socio

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| Cedula | TEXTO(20) | NVARCHAR(20) | No | UNICO |  |  |
| Nombre | TEXTO(100) | NVARCHAR(100) | No |  |  |  |
| Email | TEXTO(150) | NVARCHAR(150) | Sí | UNICO |  |  |
| Activo | BOOLEANO | BIT | No |  | VERDADERO |  |
| FechaRegistro | FECHAHORA | DATETIME2 | No |  | AHORA |  |

## Prestamo

| Columna | Tipo | SQL Server | Nulo | Clave | Defecto | Verificación |
|---|---|---|---|---|---|---|
| Id | ENTERO | INT | No | PK, AUTOINCREMENTO |  |  |
| LibroId | ENTERO | INT | No | FK → Libro.Id |  |  |
| SocioId | ENTERO | INT | No | FK → Socio.Id |  |  |
| FechaPrestamo | FECHA | DATE | No |  | AHORA |  |
| FechaDevolucion | FECHA | DATE | Sí |  |  |  |
| Estado | TEXTO(15) | NVARCHAR(15) | No |  | "PRESTADO" | EN ("PRESTADO", "DEVUELTO", "ATRASADO") |

- Relación 1:N: Libro → Prestamo por `LibroId`, al borrar: en cascada
- Relación 1:N: Socio → Prestamo por `SocioId`, al borrar: en cascada
- Índice `IX_Prestamo_Socio_Fecha` (SocioId, FechaPrestamo)

