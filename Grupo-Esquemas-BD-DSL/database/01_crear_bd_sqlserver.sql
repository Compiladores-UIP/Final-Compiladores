-- =====================================================================
-- Script SQL Server generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: CompiladorEsquemasBD — Esquemas EsquemaDSL, historial de compilaciones y tablas generadas
-- Tablas: 3 · Relaciones: 2 · Índices: 2
-- Orden de creación: EsquemasBD, Compilaciones, TablasGeneradas
-- =====================================================================

IF DB_ID(N'CompiladorEsquemasBD') IS NULL
    CREATE DATABASE [CompiladorEsquemasBD];
GO
USE [CompiladorEsquemasBD];
GO

-- Tabla EsquemasBD (línea 12)
IF OBJECT_ID(N'dbo.EsquemasBD', N'U') IS NULL
CREATE TABLE dbo.[EsquemasBD] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    [Descripcion] NVARCHAR(500) NULL,
    [Autor] NVARCHAR(100) NULL,
    [CodigoFuente] NVARCHAR(MAX) NOT NULL,
    [Estado] NVARCHAR(20) NOT NULL CONSTRAINT [DF_EsquemasBD_Estado] DEFAULT (N'Sin compilar'),
    [FechaCreacion] DATETIME2 NOT NULL CONSTRAINT [DF_EsquemasBD_FechaCreacion] DEFAULT (SYSDATETIME()),
    [FechaModificacion] DATETIME2 NOT NULL CONSTRAINT [DF_EsquemasBD_FechaModificacion] DEFAULT (SYSDATETIME()),
    [UltimaCompilacion] DATETIME2 NULL,
    CONSTRAINT [PK_EsquemasBD] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_EsquemasBD_Nombre] UNIQUE ([Nombre]),
    CONSTRAINT [CK_EsquemasBD_Estado] CHECK ([Estado] IN (N'Sin compilar', N'Exitosa', N'Con advertencias', N'Con errores'))
);
GO

-- Tabla Compilaciones (línea 26)
IF OBJECT_ID(N'dbo.Compilaciones', N'U') IS NULL
CREATE TABLE dbo.[Compilaciones] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [EsquemaBDId] INT NOT NULL,
    [Fecha] DATETIME2 NOT NULL CONSTRAINT [DF_Compilaciones_Fecha] DEFAULT (SYSDATETIME()),
    [Exitosa] BIT NOT NULL,
    [NombreBaseDatos] NVARCHAR(100) NOT NULL,
    [CantidadTokens] INT NOT NULL,
    [CantidadErrores] INT NOT NULL,
    [CantidadAdvertencias] INT NOT NULL,
    [CantidadTablas] INT NOT NULL,
    [CantidadRelaciones] INT NOT NULL,
    [CantidadRestricciones] INT NOT NULL,
    [CantidadIndices] INT NOT NULL,
    [DuracionMs] FLOAT NOT NULL,
    [EjecucionValidada] BIT NULL,
    [CodigoFuente] NVARCHAR(MAX) NOT NULL,
    [ScriptGenerado] NVARCHAR(MAX) NULL,
    [MotorScript] NVARCHAR(20) NULL,
    [Mensajes] NVARCHAR(MAX) NULL,
    CONSTRAINT [PK_Compilaciones] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Compilaciones_CantidadTokens] CHECK ([CantidadTokens] >= 0),
    CONSTRAINT [CK_Compilaciones_CantidadErrores] CHECK ([CantidadErrores] >= 0),
    CONSTRAINT [CK_Compilaciones_CantidadAdvertencias] CHECK ([CantidadAdvertencias] >= 0),
    CONSTRAINT [CK_Compilaciones_CantidadTablas] CHECK ([CantidadTablas] >= 0),
    CONSTRAINT [CK_Compilaciones_CantidadRelaciones] CHECK ([CantidadRelaciones] >= 0),
    CONSTRAINT [CK_Compilaciones_CantidadRestricciones] CHECK ([CantidadRestricciones] >= 0),
    CONSTRAINT [CK_Compilaciones_CantidadIndices] CHECK ([CantidadIndices] >= 0)
);
GO

-- Tabla TablasGeneradas (línea 48)
IF OBJECT_ID(N'dbo.TablasGeneradas', N'U') IS NULL
CREATE TABLE dbo.[TablasGeneradas] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [CompilacionId] INT NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    [Columnas] INT NOT NULL,
    [LlavePrimaria] NVARCHAR(300) NOT NULL,
    [LlavesForaneas] INT NOT NULL,
    [Restricciones] INT NOT NULL,
    [Referencias] NVARCHAR(500) NULL,
    CONSTRAINT [PK_TablasGeneradas] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_TablasGeneradas_Columnas] CHECK ([Columnas] > 0),
    CONSTRAINT [CK_TablasGeneradas_LlavesForaneas] CHECK ([LlavesForaneas] >= 0),
    CONSTRAINT [CK_TablasGeneradas_Restricciones] CHECK ([Restricciones] >= 0)
);
GO

-- Llaves foráneas (relaciones)
IF OBJECT_ID(N'dbo.FK_Compilaciones_EsquemasBD_EsquemaBDId', N'F') IS NULL
    ALTER TABLE dbo.[Compilaciones] ADD CONSTRAINT [FK_Compilaciones_EsquemasBD_EsquemaBDId]
        FOREIGN KEY ([EsquemaBDId]) REFERENCES [EsquemasBD] ([Id]) ON DELETE CASCADE;
GO
IF OBJECT_ID(N'dbo.FK_TablasGeneradas_Compilaciones_CompilacionId', N'F') IS NULL
    ALTER TABLE dbo.[TablasGeneradas] ADD CONSTRAINT [FK_TablasGeneradas_Compilaciones_CompilacionId]
        FOREIGN KEY ([CompilacionId]) REFERENCES [Compilaciones] ([Id]) ON DELETE CASCADE;
GO

-- Índices
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Compilaciones_EsquemaBDId' AND object_id = OBJECT_ID(N'dbo.Compilaciones'))
    CREATE INDEX [IX_Compilaciones_EsquemaBDId] ON dbo.[Compilaciones] ([EsquemaBDId]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TablasGeneradas_CompilacionId' AND object_id = OBJECT_ID(N'dbo.TablasGeneradas'))
    CREATE INDEX [IX_TablasGeneradas_CompilacionId] ON dbo.[TablasGeneradas] ([CompilacionId]);
GO
