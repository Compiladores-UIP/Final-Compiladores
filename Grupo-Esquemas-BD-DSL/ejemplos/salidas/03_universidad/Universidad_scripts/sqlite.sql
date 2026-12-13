-- =====================================================================
-- Script SQLite generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Universidad — Facultades, profesores, cursos, estudiantes y matrículas
-- Tablas: 5 · Relaciones: 5 · Índices: 1
-- Orden de creación: Facultad, Estudiante, Profesor, Curso, Matricula
-- =====================================================================

PRAGMA foreign_keys = ON;

-- Tabla Facultad (línea 7)
CREATE TABLE IF NOT EXISTS "Facultad" (
    "Codigo" CHAR(4) NOT NULL,
    "Nombre" VARCHAR(100) NOT NULL,
    CONSTRAINT "PK_Facultad" PRIMARY KEY ("Codigo"),
    CONSTRAINT "UQ_Facultad_Nombre" UNIQUE ("Nombre")
);

-- Tabla Estudiante (línea 29)
CREATE TABLE IF NOT EXISTS "Estudiante" (
    "Id" TEXT NOT NULL,
    "Carnet" VARCHAR(12) NOT NULL,
    "Nombre" VARCHAR(100) NOT NULL,
    "FechaNacimiento" TEXT NOT NULL,
    "Promedio" REAL NULL,
    CONSTRAINT "PK_Estudiante" PRIMARY KEY ("Id"),
    CONSTRAINT "UQ_Estudiante_Carnet" UNIQUE ("Carnet"),
    CONSTRAINT "CK_Estudiante_Promedio" CHECK ("Promedio" BETWEEN 0 AND 100)
);

-- Tabla Profesor (línea 12)
CREATE TABLE IF NOT EXISTS "Profesor" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Nombre" VARCHAR(100) NOT NULL,
    "Correo" VARCHAR(150) NOT NULL,
    "FacultadCodigo" CHAR(4) NOT NULL,
    CONSTRAINT "UQ_Profesor_Correo" UNIQUE ("Correo"),
    CONSTRAINT "FK_Profesor_Facultad_FacultadCodigo" FOREIGN KEY ("FacultadCodigo") REFERENCES "Facultad" ("Codigo")
);

-- Tabla Curso (línea 19)
CREATE TABLE IF NOT EXISTS "Curso" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Codigo" VARCHAR(10) NOT NULL,
    "Nombre" VARCHAR(120) NOT NULL,
    "Creditos" INTEGER NOT NULL,
    "Descripcion" TEXT NULL,
    "ProfesorId" INTEGER NULL,
    "PrerrequisitoId" INTEGER NULL,
    CONSTRAINT "UQ_Curso_Codigo" UNIQUE ("Codigo"),
    CONSTRAINT "CK_Curso_Creditos" CHECK ("Creditos" BETWEEN 1 AND 6),
    CONSTRAINT "FK_Curso_Profesor_ProfesorId" FOREIGN KEY ("ProfesorId") REFERENCES "Profesor" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Curso_Curso_PrerrequisitoId" FOREIGN KEY ("PrerrequisitoId") REFERENCES "Curso" ("Id")
);

-- Tabla Matricula (línea 38)
CREATE TABLE IF NOT EXISTS "Matricula" (
    "EstudianteId" TEXT NOT NULL,
    "CursoId" INTEGER NOT NULL,
    "Periodo" VARCHAR(10) NOT NULL,
    "Nota" DECIMAL(5, 2) NULL,
    "FechaMatricula" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT "PK_Matricula" PRIMARY KEY ("EstudianteId", "CursoId", "Periodo"),
    CONSTRAINT "CK_Matricula_Nota" CHECK ("Nota" BETWEEN 0 AND 100),
    CONSTRAINT "FK_Matricula_Estudiante_EstudianteId" FOREIGN KEY ("EstudianteId") REFERENCES "Estudiante" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Matricula_Curso_CursoId" FOREIGN KEY ("CursoId") REFERENCES "Curso" ("Id") ON DELETE CASCADE
);

-- Índices
CREATE INDEX IF NOT EXISTS "IX_Matricula_Periodo" ON "Matricula" ("Periodo");
