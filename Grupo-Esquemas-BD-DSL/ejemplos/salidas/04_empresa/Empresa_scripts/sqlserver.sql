-- =====================================================================
-- Script SQL Server generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Empresa — Departamentos, empleados, proyectos y asignaciones
-- Tablas: 4 · Relaciones: 6 · Índices: 1
-- Orden de creación: Departamento, Empleado, Proyecto, Asignacion
-- =====================================================================

IF DB_ID(N'Empresa') IS NULL
    CREATE DATABASE [Empresa];
GO
USE [Empresa];
GO

-- Tabla Departamento (línea 7)
IF OBJECT_ID(N'dbo.Departamento', N'U') IS NULL
CREATE TABLE dbo.[Departamento] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Nombre] NVARCHAR(80) NOT NULL,
    [Presupuesto] DECIMAL(14, 2) NULL CONSTRAINT [DF_Departamento_Presupuesto] DEFAULT (0),
    [JefeId] INT NULL,
    CONSTRAINT [PK_Departamento] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Departamento_Nombre] UNIQUE ([Nombre]),
    CONSTRAINT [CK_Departamento_Presupuesto] CHECK ([Presupuesto] >= 0)
);
GO

-- Tabla Empleado (línea 14)
IF OBJECT_ID(N'dbo.Empleado', N'U') IS NULL
CREATE TABLE dbo.[Empleado] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Cedula] NVARCHAR(20) NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    [Salario] DECIMAL(10, 2) NOT NULL,
    [FechaIngreso] DATE NOT NULL,
    [DepartamentoId] INT NOT NULL,
    [SupervisorId] INT NULL,
    CONSTRAINT [PK_Empleado] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Empleado_Cedula] UNIQUE ([Cedula]),
    CONSTRAINT [CK_Empleado_Salario] CHECK ([Salario] > 0)
);
GO

-- Tabla Proyecto (línea 24)
IF OBJECT_ID(N'dbo.Proyecto', N'U') IS NULL
CREATE TABLE dbo.[Proyecto] (
    [Id] BIGINT IDENTITY(1,1) NOT NULL,
    [Nombre] NVARCHAR(120) NOT NULL,
    [Estado] NVARCHAR(12) NOT NULL CONSTRAINT [DF_Proyecto_Estado] DEFAULT (N'PLANIFICADO'),
    [DepartamentoId] INT NOT NULL,
    CONSTRAINT [PK_Proyecto] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Proyecto_Estado] CHECK ([Estado] IN (N'PLANIFICADO', N'EN_CURSO', N'CERRADO'))
);
GO

-- Tabla Asignacion (línea 31)
IF OBJECT_ID(N'dbo.Asignacion', N'U') IS NULL
CREATE TABLE dbo.[Asignacion] (
    [EmpleadoId] INT NOT NULL,
    [ProyectoId] BIGINT NOT NULL,
    [Horas] INT NOT NULL CONSTRAINT [DF_Asignacion_Horas] DEFAULT (0),
    CONSTRAINT [PK_Asignacion] PRIMARY KEY ([EmpleadoId], [ProyectoId]),
    CONSTRAINT [CK_Asignacion_Horas] CHECK ([Horas] BETWEEN 0 AND 60)
);
GO

-- Llaves foráneas (relaciones)
IF OBJECT_ID(N'dbo.FK_Departamento_Empleado_JefeId', N'F') IS NULL
    ALTER TABLE dbo.[Departamento] ADD CONSTRAINT [FK_Departamento_Empleado_JefeId]
        FOREIGN KEY ([JefeId]) REFERENCES [Empleado] ([Id]) ON DELETE SET NULL;
GO
IF OBJECT_ID(N'dbo.FK_Empleado_Departamento_DepartamentoId', N'F') IS NULL
    ALTER TABLE dbo.[Empleado] ADD CONSTRAINT [FK_Empleado_Departamento_DepartamentoId]
        FOREIGN KEY ([DepartamentoId]) REFERENCES [Departamento] ([Id]) ON DELETE NO ACTION;
GO
IF OBJECT_ID(N'dbo.FK_Empleado_Empleado_SupervisorId', N'F') IS NULL
    ALTER TABLE dbo.[Empleado] ADD CONSTRAINT [FK_Empleado_Empleado_SupervisorId]
        FOREIGN KEY ([SupervisorId]) REFERENCES [Empleado] ([Id]);
GO
IF OBJECT_ID(N'dbo.FK_Proyecto_Departamento_DepartamentoId', N'F') IS NULL
    ALTER TABLE dbo.[Proyecto] ADD CONSTRAINT [FK_Proyecto_Departamento_DepartamentoId]
        FOREIGN KEY ([DepartamentoId]) REFERENCES [Departamento] ([Id]);
GO
IF OBJECT_ID(N'dbo.FK_Asignacion_Empleado_EmpleadoId', N'F') IS NULL
    ALTER TABLE dbo.[Asignacion] ADD CONSTRAINT [FK_Asignacion_Empleado_EmpleadoId]
        FOREIGN KEY ([EmpleadoId]) REFERENCES [Empleado] ([Id]) ON DELETE CASCADE;
GO
IF OBJECT_ID(N'dbo.FK_Asignacion_Proyecto_ProyectoId', N'F') IS NULL
    ALTER TABLE dbo.[Asignacion] ADD CONSTRAINT [FK_Asignacion_Proyecto_ProyectoId]
        FOREIGN KEY ([ProyectoId]) REFERENCES [Proyecto] ([Id]) ON DELETE CASCADE;
GO

-- Índices
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Empleado_Nombre' AND object_id = OBJECT_ID(N'dbo.Empleado'))
    CREATE INDEX [IX_Empleado_Nombre] ON dbo.[Empleado] ([Nombre]);
GO
