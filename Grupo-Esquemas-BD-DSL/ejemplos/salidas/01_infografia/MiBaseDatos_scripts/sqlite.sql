-- =====================================================================
-- Script SQLite generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: MiBaseDatos
-- Tablas: 2 · Relaciones: 1 · Índices: 0
-- Orden de creación: Rol, Usuario
-- =====================================================================

PRAGMA foreign_keys = ON;

-- Tabla Rol (línea 9)
CREATE TABLE IF NOT EXISTS "Rol" (
    "Id" INTEGER NOT NULL,
    "Nombre" VARCHAR(255) NULL,
    CONSTRAINT "PK_Rol" PRIMARY KEY ("Id")
);

-- Tabla Usuario (línea 2)
CREATE TABLE IF NOT EXISTS "Usuario" (
    "Id" INTEGER NOT NULL,
    "Nombre" VARCHAR(255) NULL,
    "Email" VARCHAR(255) NULL,
    "RolId" INTEGER NULL,
    CONSTRAINT "PK_Usuario" PRIMARY KEY ("Id"),
    CONSTRAINT "UQ_Usuario_Email" UNIQUE ("Email"),
    CONSTRAINT "FK_Usuario_Rol_RolId" FOREIGN KEY ("RolId") REFERENCES "Rol" ("Id")
);
