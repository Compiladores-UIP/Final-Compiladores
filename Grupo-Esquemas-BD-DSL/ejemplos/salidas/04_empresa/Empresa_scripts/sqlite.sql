-- =====================================================================
-- Script SQLite generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Empresa — Departamentos, empleados, proyectos y asignaciones
-- Tablas: 4 · Relaciones: 6 · Índices: 1
-- Orden de creación: Departamento, Empleado, Proyecto, Asignacion
-- =====================================================================

PRAGMA foreign_keys = ON;

-- Tabla Departamento (línea 7)
CREATE TABLE IF NOT EXISTS "Departamento" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Nombre" VARCHAR(80) NOT NULL,
    "Presupuesto" DECIMAL(14, 2) NULL DEFAULT 0,
    "JefeId" INTEGER NULL,
    CONSTRAINT "UQ_Departamento_Nombre" UNIQUE ("Nombre"),
    CONSTRAINT "CK_Departamento_Presupuesto" CHECK ("Presupuesto" >= 0),
    CONSTRAINT "FK_Departamento_Empleado_JefeId" FOREIGN KEY ("JefeId") REFERENCES "Empleado" ("Id") ON DELETE SET NULL
);

-- Tabla Empleado (línea 14)
CREATE TABLE IF NOT EXISTS "Empleado" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Cedula" VARCHAR(20) NOT NULL,
    "Nombre" VARCHAR(100) NOT NULL,
    "Salario" DECIMAL(10, 2) NOT NULL,
    "FechaIngreso" TEXT NOT NULL,
    "DepartamentoId" INTEGER NOT NULL,
    "SupervisorId" INTEGER NULL,
    CONSTRAINT "UQ_Empleado_Cedula" UNIQUE ("Cedula"),
    CONSTRAINT "CK_Empleado_Salario" CHECK ("Salario" > 0),
    CONSTRAINT "FK_Empleado_Departamento_DepartamentoId" FOREIGN KEY ("DepartamentoId") REFERENCES "Departamento" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Empleado_Empleado_SupervisorId" FOREIGN KEY ("SupervisorId") REFERENCES "Empleado" ("Id")
);

-- Tabla Proyecto (línea 24)
CREATE TABLE IF NOT EXISTS "Proyecto" (
    "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
    "Nombre" VARCHAR(120) NOT NULL,
    "Estado" VARCHAR(12) NOT NULL DEFAULT 'PLANIFICADO',
    "DepartamentoId" INTEGER NOT NULL,
    CONSTRAINT "CK_Proyecto_Estado" CHECK ("Estado" IN ('PLANIFICADO', 'EN_CURSO', 'CERRADO')),
    CONSTRAINT "FK_Proyecto_Departamento_DepartamentoId" FOREIGN KEY ("DepartamentoId") REFERENCES "Departamento" ("Id")
);

-- Tabla Asignacion (línea 31)
CREATE TABLE IF NOT EXISTS "Asignacion" (
    "EmpleadoId" INTEGER NOT NULL,
    "ProyectoId" INTEGER NOT NULL,
    "Horas" INTEGER NOT NULL DEFAULT 0,
    CONSTRAINT "PK_Asignacion" PRIMARY KEY ("EmpleadoId", "ProyectoId"),
    CONSTRAINT "CK_Asignacion_Horas" CHECK ("Horas" BETWEEN 0 AND 60),
    CONSTRAINT "FK_Asignacion_Empleado_EmpleadoId" FOREIGN KEY ("EmpleadoId") REFERENCES "Empleado" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Asignacion_Proyecto_ProyectoId" FOREIGN KEY ("ProyectoId") REFERENCES "Proyecto" ("Id") ON DELETE CASCADE
);

-- Índices
CREATE INDEX IF NOT EXISTS "IX_Empleado_Nombre" ON "Empleado" ("Nombre");
