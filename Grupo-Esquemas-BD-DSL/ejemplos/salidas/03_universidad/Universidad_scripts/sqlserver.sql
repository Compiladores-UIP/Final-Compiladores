-- =====================================================================
-- Script SQL Server generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Universidad — Facultades, profesores, cursos, estudiantes y matrículas
-- Tablas: 5 · Relaciones: 5 · Índices: 1
-- Orden de creación: Facultad, Estudiante, Profesor, Curso, Matricula
-- =====================================================================

IF DB_ID(N'Universidad') IS NULL
    CREATE DATABASE [Universidad];
GO
USE [Universidad];
GO

-- Tabla Facultad (línea 7)
IF OBJECT_ID(N'dbo.Facultad', N'U') IS NULL
CREATE TABLE dbo.[Facultad] (
    [Codigo] NCHAR(4) NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    CONSTRAINT [PK_Facultad] PRIMARY KEY ([Codigo]),
    CONSTRAINT [UQ_Facultad_Nombre] UNIQUE ([Nombre])
);
GO

-- Tabla Estudiante (línea 29)
IF OBJECT_ID(N'dbo.Estudiante', N'U') IS NULL
CREATE TABLE dbo.[Estudiante] (
    [Id] UNIQUEIDENTIFIER NOT NULL,
    [Carnet] NVARCHAR(12) NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    [FechaNacimiento] DATE NOT NULL,
    [Promedio] FLOAT NULL,
    CONSTRAINT [PK_Estudiante] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Estudiante_Carnet] UNIQUE ([Carnet]),
    CONSTRAINT [CK_Estudiante_Promedio] CHECK ([Promedio] BETWEEN 0 AND 100)
);
GO

-- Tabla Profesor (línea 12)
IF OBJECT_ID(N'dbo.Profesor', N'U') IS NULL
CREATE TABLE dbo.[Profesor] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    [Correo] NVARCHAR(150) NOT NULL,
    [FacultadCodigo] NCHAR(4) NOT NULL,
    CONSTRAINT [PK_Profesor] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Profesor_Correo] UNIQUE ([Correo])
);
GO

-- Tabla Curso (línea 19)
IF OBJECT_ID(N'dbo.Curso', N'U') IS NULL
CREATE TABLE dbo.[Curso] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Codigo] NVARCHAR(10) NOT NULL,
    [Nombre] NVARCHAR(120) NOT NULL,
    [Creditos] INT NOT NULL,
    [Descripcion] NVARCHAR(MAX) NULL,
    [ProfesorId] INT NULL,
    [PrerrequisitoId] INT NULL,
    CONSTRAINT [PK_Curso] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Curso_Codigo] UNIQUE ([Codigo]),
    CONSTRAINT [CK_Curso_Creditos] CHECK ([Creditos] BETWEEN 1 AND 6)
);
GO

-- Tabla Matricula (línea 38)
IF OBJECT_ID(N'dbo.Matricula', N'U') IS NULL
CREATE TABLE dbo.[Matricula] (
    [EstudianteId] UNIQUEIDENTIFIER NOT NULL,
    [CursoId] INT NOT NULL,
    [Periodo] NVARCHAR(10) NOT NULL,
    [Nota] DECIMAL(5, 2) NULL,
    [FechaMatricula] DATETIME2 NOT NULL CONSTRAINT [DF_Matricula_FechaMatricula] DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_Matricula] PRIMARY KEY ([EstudianteId], [CursoId], [Periodo]),
    CONSTRAINT [CK_Matricula_Nota] CHECK ([Nota] BETWEEN 0 AND 100)
);
GO

-- Llaves foráneas (relaciones)
IF OBJECT_ID(N'dbo.FK_Profesor_Facultad_FacultadCodigo', N'F') IS NULL
    ALTER TABLE dbo.[Profesor] ADD CONSTRAINT [FK_Profesor_Facultad_FacultadCodigo]
        FOREIGN KEY ([FacultadCodigo]) REFERENCES [Facultad] ([Codigo]);
GO
IF OBJECT_ID(N'dbo.FK_Curso_Profesor_ProfesorId', N'F') IS NULL
    ALTER TABLE dbo.[Curso] ADD CONSTRAINT [FK_Curso_Profesor_ProfesorId]
        FOREIGN KEY ([ProfesorId]) REFERENCES [Profesor] ([Id]) ON DELETE SET NULL;
GO
IF OBJECT_ID(N'dbo.FK_Curso_Curso_PrerrequisitoId', N'F') IS NULL
    ALTER TABLE dbo.[Curso] ADD CONSTRAINT [FK_Curso_Curso_PrerrequisitoId]
        FOREIGN KEY ([PrerrequisitoId]) REFERENCES [Curso] ([Id]);
GO
IF OBJECT_ID(N'dbo.FK_Matricula_Estudiante_EstudianteId', N'F') IS NULL
    ALTER TABLE dbo.[Matricula] ADD CONSTRAINT [FK_Matricula_Estudiante_EstudianteId]
        FOREIGN KEY ([EstudianteId]) REFERENCES [Estudiante] ([Id]) ON DELETE CASCADE;
GO
IF OBJECT_ID(N'dbo.FK_Matricula_Curso_CursoId', N'F') IS NULL
    ALTER TABLE dbo.[Matricula] ADD CONSTRAINT [FK_Matricula_Curso_CursoId]
        FOREIGN KEY ([CursoId]) REFERENCES [Curso] ([Id]) ON DELETE CASCADE;
GO

-- Índices
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Matricula_Periodo' AND object_id = OBJECT_ID(N'dbo.Matricula'))
    CREATE INDEX [IX_Matricula_Periodo] ON dbo.[Matricula] ([Periodo]);
GO
