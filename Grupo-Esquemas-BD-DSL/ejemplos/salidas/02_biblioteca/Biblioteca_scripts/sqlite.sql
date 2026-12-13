-- =====================================================================
-- Script SQLite generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Biblioteca — Control de libros y préstamos de una biblioteca
-- Tablas: 5 · Relaciones: 4 · Índices: 2
-- Orden de creación: Autor, Categoria, Socio, Libro, Prestamo
-- =====================================================================

PRAGMA foreign_keys = ON;

-- Tabla Autor (línea 7)
CREATE TABLE IF NOT EXISTS "Autor" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Nombre" VARCHAR(100) NOT NULL,
    "Pais" VARCHAR(60) NULL
);

-- Tabla Categoria (línea 13)
CREATE TABLE IF NOT EXISTS "Categoria" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Nombre" VARCHAR(60) NOT NULL,
    CONSTRAINT "UQ_Categoria_Nombre" UNIQUE ("Nombre")
);

-- Tabla Socio (línea 30)
CREATE TABLE IF NOT EXISTS "Socio" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Cedula" VARCHAR(20) NOT NULL,
    "Nombre" VARCHAR(100) NOT NULL,
    "Email" VARCHAR(150) NULL,
    "Activo" INTEGER NOT NULL DEFAULT 1,
    "FechaRegistro" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT "UQ_Socio_Cedula" UNIQUE ("Cedula"),
    CONSTRAINT "UQ_Socio_Email" UNIQUE ("Email"),
    CONSTRAINT "CK_Socio_Activo_Booleano" CHECK ("Activo" IN (0, 1))
);

-- Tabla Libro (línea 19)
CREATE TABLE IF NOT EXISTS "Libro" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Isbn" CHAR(13) NOT NULL,
    "Titulo" VARCHAR(150) NOT NULL,
    "Anio" INTEGER NULL,
    "Precio" DECIMAL(10, 2) NOT NULL DEFAULT 0,
    "Ejemplares" INTEGER NOT NULL DEFAULT 1,
    "AutorId" INTEGER NOT NULL,
    "CategoriaId" INTEGER NULL,
    CONSTRAINT "UQ_Libro_Isbn" UNIQUE ("Isbn"),
    CONSTRAINT "CK_Libro_Anio" CHECK ("Anio" BETWEEN 1450 AND 2100),
    CONSTRAINT "CK_Libro_Precio" CHECK ("Precio" >= 0),
    CONSTRAINT "CK_Libro_Ejemplares" CHECK ("Ejemplares" >= 0),
    CONSTRAINT "FK_Libro_Autor_AutorId" FOREIGN KEY ("AutorId") REFERENCES "Autor" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Libro_Categoria_CategoriaId" FOREIGN KEY ("CategoriaId") REFERENCES "Categoria" ("Id") ON DELETE SET NULL
);

-- Tabla Prestamo (línea 39)
CREATE TABLE IF NOT EXISTS "Prestamo" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "LibroId" INTEGER NOT NULL,
    "SocioId" INTEGER NOT NULL,
    "FechaPrestamo" TEXT NOT NULL DEFAULT (CURRENT_DATE),
    "FechaDevolucion" TEXT NULL,
    "Estado" VARCHAR(15) NOT NULL DEFAULT 'PRESTADO',
    CONSTRAINT "CK_Prestamo_Estado" CHECK ("Estado" IN ('PRESTADO', 'DEVUELTO', 'ATRASADO')),
    CONSTRAINT "FK_Prestamo_Libro_LibroId" FOREIGN KEY ("LibroId") REFERENCES "Libro" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Prestamo_Socio_SocioId" FOREIGN KEY ("SocioId") REFERENCES "Socio" ("Id") ON DELETE CASCADE
);

-- Índices
CREATE INDEX IF NOT EXISTS "IX_Libro_Titulo" ON "Libro" ("Titulo");
CREATE INDEX IF NOT EXISTS "IX_Prestamo_Socio_Fecha" ON "Prestamo" ("SocioId", "FechaPrestamo");
