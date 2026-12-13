-- =====================================================================
-- Script PostgreSQL generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: MiBaseDatos
-- Tablas: 2 · Relaciones: 1 · Índices: 0
-- Orden de creación: Rol, Usuario
-- =====================================================================

-- PostgreSQL no permite CREATE DATABASE dentro de un script transaccional.
-- Ejecute una vez:  CREATE DATABASE "mibasedatos";  y conéctese a ella antes de correr este script.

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
    CONSTRAINT "UQ_Usuario_Email" UNIQUE ("Email")
);

-- Llaves foráneas (relaciones); el bloque DO evita errores si ya existen.
DO $$ BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Usuario_Rol_RolId') THEN
        ALTER TABLE "Usuario" ADD CONSTRAINT "FK_Usuario_Rol_RolId"
            FOREIGN KEY ("RolId") REFERENCES "Rol" ("Id");
    END IF;
END $$;
