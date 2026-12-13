-- =====================================================================
-- Script SQLite generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: CompiladorEsquemasBD — Esquemas EsquemaDSL, historial de compilaciones y tablas generadas
-- Tablas: 3 · Relaciones: 2 · Índices: 2
-- Orden de creación: EsquemasBD, Compilaciones, TablasGeneradas
-- =====================================================================

PRAGMA foreign_keys = ON;

-- Tabla EsquemasBD (línea 12)
CREATE TABLE IF NOT EXISTS "EsquemasBD" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Nombre" VARCHAR(100) NOT NULL,
    "Descripcion" VARCHAR(500) NULL,
    "Autor" VARCHAR(100) NULL,
    "CodigoFuente" TEXT NOT NULL,
    "Estado" VARCHAR(20) NOT NULL DEFAULT 'Sin compilar',
    "FechaCreacion" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    "FechaModificacion" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    "UltimaCompilacion" TEXT NULL,
    CONSTRAINT "UQ_EsquemasBD_Nombre" UNIQUE ("Nombre"),
    CONSTRAINT "CK_EsquemasBD_Estado" CHECK ("Estado" IN ('Sin compilar', 'Exitosa', 'Con advertencias', 'Con errores'))
);

-- Tabla Compilaciones (línea 26)
CREATE TABLE IF NOT EXISTS "Compilaciones" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "EsquemaBDId" INTEGER NOT NULL,
    "Fecha" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    "Exitosa" INTEGER NOT NULL,
    "NombreBaseDatos" VARCHAR(100) NOT NULL,
    "CantidadTokens" INTEGER NOT NULL,
    "CantidadErrores" INTEGER NOT NULL,
    "CantidadAdvertencias" INTEGER NOT NULL,
    "CantidadTablas" INTEGER NOT NULL,
    "CantidadRelaciones" INTEGER NOT NULL,
    "CantidadRestricciones" INTEGER NOT NULL,
    "CantidadIndices" INTEGER NOT NULL,
    "DuracionMs" REAL NOT NULL,
    "EjecucionValidada" INTEGER NULL,
    "CodigoFuente" TEXT NOT NULL,
    "ScriptGenerado" TEXT NULL,
    "MotorScript" VARCHAR(20) NULL,
    "Mensajes" TEXT NULL,
    CONSTRAINT "CK_Compilaciones_CantidadTokens" CHECK ("CantidadTokens" >= 0),
    CONSTRAINT "CK_Compilaciones_CantidadErrores" CHECK ("CantidadErrores" >= 0),
    CONSTRAINT "CK_Compilaciones_CantidadAdvertencias" CHECK ("CantidadAdvertencias" >= 0),
    CONSTRAINT "CK_Compilaciones_CantidadTablas" CHECK ("CantidadTablas" >= 0),
    CONSTRAINT "CK_Compilaciones_CantidadRelaciones" CHECK ("CantidadRelaciones" >= 0),
    CONSTRAINT "CK_Compilaciones_CantidadRestricciones" CHECK ("CantidadRestricciones" >= 0),
    CONSTRAINT "CK_Compilaciones_CantidadIndices" CHECK ("CantidadIndices" >= 0),
    CONSTRAINT "CK_Compilaciones_Exitosa_Booleano" CHECK ("Exitosa" IN (0, 1)),
    CONSTRAINT "CK_Compilaciones_EjecucionValidada_Booleano" CHECK ("EjecucionValidada" IN (0, 1)),
    CONSTRAINT "FK_Compilaciones_EsquemasBD_EsquemaBDId" FOREIGN KEY ("EsquemaBDId") REFERENCES "EsquemasBD" ("Id") ON DELETE CASCADE
);

-- Tabla TablasGeneradas (línea 48)
CREATE TABLE IF NOT EXISTS "TablasGeneradas" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "CompilacionId" INTEGER NOT NULL,
    "Nombre" VARCHAR(100) NOT NULL,
    "Columnas" INTEGER NOT NULL,
    "LlavePrimaria" VARCHAR(300) NOT NULL,
    "LlavesForaneas" INTEGER NOT NULL,
    "Restricciones" INTEGER NOT NULL,
    "Referencias" VARCHAR(500) NULL,
    CONSTRAINT "CK_TablasGeneradas_Columnas" CHECK ("Columnas" > 0),
    CONSTRAINT "CK_TablasGeneradas_LlavesForaneas" CHECK ("LlavesForaneas" >= 0),
    CONSTRAINT "CK_TablasGeneradas_Restricciones" CHECK ("Restricciones" >= 0),
    CONSTRAINT "FK_TablasGeneradas_Compilaciones_CompilacionId" FOREIGN KEY ("CompilacionId") REFERENCES "Compilaciones" ("Id") ON DELETE CASCADE
);

-- Índices
CREATE INDEX IF NOT EXISTS "IX_Compilaciones_EsquemaBDId" ON "Compilaciones" ("EsquemaBDId");
CREATE INDEX IF NOT EXISTS "IX_TablasGeneradas_CompilacionId" ON "TablasGeneradas" ("CompilacionId");
