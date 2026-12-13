-- =====================================================================
-- Script SQL Server generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Biblioteca — Control de libros y préstamos de una biblioteca
-- Tablas: 5 · Relaciones: 4 · Índices: 2
-- Orden de creación: Autor, Categoria, Socio, Libro, Prestamo
-- =====================================================================

IF DB_ID(N'Biblioteca') IS NULL
    CREATE DATABASE [Biblioteca];
GO
USE [Biblioteca];
GO

-- Tabla Autor (línea 7)
IF OBJECT_ID(N'dbo.Autor', N'U') IS NULL
CREATE TABLE dbo.[Autor] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    [Pais] NVARCHAR(60) NULL,
    CONSTRAINT [PK_Autor] PRIMARY KEY ([Id])
);
GO

-- Tabla Categoria (línea 13)
IF OBJECT_ID(N'dbo.Categoria', N'U') IS NULL
CREATE TABLE dbo.[Categoria] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Nombre] NVARCHAR(60) NOT NULL,
    CONSTRAINT [PK_Categoria] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Categoria_Nombre] UNIQUE ([Nombre])
);
GO

-- Tabla Socio (línea 30)
IF OBJECT_ID(N'dbo.Socio', N'U') IS NULL
CREATE TABLE dbo.[Socio] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Cedula] NVARCHAR(20) NOT NULL,
    [Nombre] NVARCHAR(100) NOT NULL,
    [Email] NVARCHAR(150) NULL,
    [Activo] BIT NOT NULL CONSTRAINT [DF_Socio_Activo] DEFAULT (1),
    [FechaRegistro] DATETIME2 NOT NULL CONSTRAINT [DF_Socio_FechaRegistro] DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_Socio] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Socio_Cedula] UNIQUE ([Cedula])
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_Socio_Email')
    CREATE UNIQUE INDEX [UQ_Socio_Email] ON dbo.[Socio] ([Email]) WHERE [Email] IS NOT NULL;
GO

-- Tabla Libro (línea 19)
IF OBJECT_ID(N'dbo.Libro', N'U') IS NULL
CREATE TABLE dbo.[Libro] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [Isbn] NCHAR(13) NOT NULL,
    [Titulo] NVARCHAR(150) NOT NULL,
    [Anio] INT NULL,
    [Precio] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Libro_Precio] DEFAULT (0),
    [Ejemplares] INT NOT NULL CONSTRAINT [DF_Libro_Ejemplares] DEFAULT (1),
    [AutorId] INT NOT NULL,
    [CategoriaId] INT NULL,
    CONSTRAINT [PK_Libro] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Libro_Isbn] UNIQUE ([Isbn]),
    CONSTRAINT [CK_Libro_Anio] CHECK ([Anio] BETWEEN 1450 AND 2100),
    CONSTRAINT [CK_Libro_Precio] CHECK ([Precio] >= 0),
    CONSTRAINT [CK_Libro_Ejemplares] CHECK ([Ejemplares] >= 0)
);
GO

-- Tabla Prestamo (línea 39)
IF OBJECT_ID(N'dbo.Prestamo', N'U') IS NULL
CREATE TABLE dbo.[Prestamo] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [LibroId] INT NOT NULL,
    [SocioId] INT NOT NULL,
    [FechaPrestamo] DATE NOT NULL CONSTRAINT [DF_Prestamo_FechaPrestamo] DEFAULT (CAST(GETDATE() AS DATE)),
    [FechaDevolucion] DATE NULL,
    [Estado] NVARCHAR(15) NOT NULL CONSTRAINT [DF_Prestamo_Estado] DEFAULT (N'PRESTADO'),
    CONSTRAINT [PK_Prestamo] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Prestamo_Estado] CHECK ([Estado] IN (N'PRESTADO', N'DEVUELTO', N'ATRASADO'))
);
GO

-- Llaves foráneas (relaciones)
IF OBJECT_ID(N'dbo.FK_Libro_Autor_AutorId', N'F') IS NULL
    ALTER TABLE dbo.[Libro] ADD CONSTRAINT [FK_Libro_Autor_AutorId]
        FOREIGN KEY ([AutorId]) REFERENCES [Autor] ([Id]) ON DELETE NO ACTION;
GO
IF OBJECT_ID(N'dbo.FK_Libro_Categoria_CategoriaId', N'F') IS NULL
    ALTER TABLE dbo.[Libro] ADD CONSTRAINT [FK_Libro_Categoria_CategoriaId]
        FOREIGN KEY ([CategoriaId]) REFERENCES [Categoria] ([Id]) ON DELETE SET NULL;
GO
IF OBJECT_ID(N'dbo.FK_Prestamo_Libro_LibroId', N'F') IS NULL
    ALTER TABLE dbo.[Prestamo] ADD CONSTRAINT [FK_Prestamo_Libro_LibroId]
        FOREIGN KEY ([LibroId]) REFERENCES [Libro] ([Id]) ON DELETE CASCADE;
GO
IF OBJECT_ID(N'dbo.FK_Prestamo_Socio_SocioId', N'F') IS NULL
    ALTER TABLE dbo.[Prestamo] ADD CONSTRAINT [FK_Prestamo_Socio_SocioId]
        FOREIGN KEY ([SocioId]) REFERENCES [Socio] ([Id]) ON DELETE CASCADE;
GO

-- Índices
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Libro_Titulo' AND object_id = OBJECT_ID(N'dbo.Libro'))
    CREATE INDEX [IX_Libro_Titulo] ON dbo.[Libro] ([Titulo]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Prestamo_Socio_Fecha' AND object_id = OBJECT_ID(N'dbo.Prestamo'))
    CREATE INDEX [IX_Prestamo_Socio_Fecha] ON dbo.[Prestamo] ([SocioId], [FechaPrestamo]);
GO
