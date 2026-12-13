-- =====================================================================
-- Script SQL Server generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: MiBaseDatos
-- Tablas: 2 · Relaciones: 1 · Índices: 0
-- Orden de creación: Rol, Usuario
-- =====================================================================

IF DB_ID(N'MiBaseDatos') IS NULL
    CREATE DATABASE [MiBaseDatos];
GO
USE [MiBaseDatos];
GO

-- Tabla Rol (línea 9)
IF OBJECT_ID(N'dbo.Rol', N'U') IS NULL
CREATE TABLE dbo.[Rol] (
    [Id] INT NOT NULL,
    [Nombre] NVARCHAR(255) NULL,
    CONSTRAINT [PK_Rol] PRIMARY KEY ([Id])
);
GO

-- Tabla Usuario (línea 2)
IF OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
CREATE TABLE dbo.[Usuario] (
    [Id] INT NOT NULL,
    [Nombre] NVARCHAR(255) NULL,
    [Email] NVARCHAR(255) NULL,
    [RolId] INT NULL,
    CONSTRAINT [PK_Usuario] PRIMARY KEY ([Id])
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_Usuario_Email')
    CREATE UNIQUE INDEX [UQ_Usuario_Email] ON dbo.[Usuario] ([Email]) WHERE [Email] IS NOT NULL;
GO

-- Llaves foráneas (relaciones)
IF OBJECT_ID(N'dbo.FK_Usuario_Rol_RolId', N'F') IS NULL
    ALTER TABLE dbo.[Usuario] ADD CONSTRAINT [FK_Usuario_Rol_RolId]
        FOREIGN KEY ([RolId]) REFERENCES [Rol] ([Id]);
GO
