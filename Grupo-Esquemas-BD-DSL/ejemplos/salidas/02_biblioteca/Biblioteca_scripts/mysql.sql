-- =====================================================================
-- Script MySQL generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Biblioteca — Control de libros y préstamos de una biblioteca
-- Tablas: 5 · Relaciones: 4 · Índices: 2
-- Orden de creación: Autor, Categoria, Socio, Libro, Prestamo
-- =====================================================================

CREATE DATABASE IF NOT EXISTS `Biblioteca` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `Biblioteca`;

-- Permite crear las llaves foráneas sin importar el orden de las tablas.
SET FOREIGN_KEY_CHECKS = 0;

-- Tabla Autor (línea 7)
CREATE TABLE IF NOT EXISTS `Autor` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Nombre` VARCHAR(100) NOT NULL,
    `Pais` VARCHAR(60) NULL,
    CONSTRAINT `PK_Autor` PRIMARY KEY (`Id`)
) ENGINE = InnoDB;

-- Tabla Categoria (línea 13)
CREATE TABLE IF NOT EXISTS `Categoria` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Nombre` VARCHAR(60) NOT NULL,
    CONSTRAINT `PK_Categoria` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Categoria_Nombre` UNIQUE (`Nombre`)
) ENGINE = InnoDB;

-- Tabla Socio (línea 30)
CREATE TABLE IF NOT EXISTS `Socio` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Cedula` VARCHAR(20) NOT NULL,
    `Nombre` VARCHAR(100) NOT NULL,
    `Email` VARCHAR(150) NULL,
    `Activo` BOOLEAN NOT NULL DEFAULT TRUE,
    `FechaRegistro` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT `PK_Socio` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Socio_Cedula` UNIQUE (`Cedula`),
    CONSTRAINT `UQ_Socio_Email` UNIQUE (`Email`)
) ENGINE = InnoDB;

-- Tabla Libro (línea 19)
CREATE TABLE IF NOT EXISTS `Libro` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Isbn` CHAR(13) NOT NULL,
    `Titulo` VARCHAR(150) NOT NULL,
    `Anio` INT NULL,
    `Precio` DECIMAL(10, 2) NOT NULL DEFAULT 0,
    `Ejemplares` INT NOT NULL DEFAULT 1,
    `AutorId` INT NOT NULL,
    `CategoriaId` INT NULL,
    CONSTRAINT `PK_Libro` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Libro_Isbn` UNIQUE (`Isbn`),
    CONSTRAINT `CK_Libro_Anio` CHECK (`Anio` BETWEEN 1450 AND 2100),
    CONSTRAINT `CK_Libro_Precio` CHECK (`Precio` >= 0),
    CONSTRAINT `CK_Libro_Ejemplares` CHECK (`Ejemplares` >= 0),
    CONSTRAINT `FK_Libro_Autor_AutorId` FOREIGN KEY (`AutorId`) REFERENCES `Autor` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Libro_Categoria_CategoriaId` FOREIGN KEY (`CategoriaId`) REFERENCES `Categoria` (`Id`) ON DELETE SET NULL,
    INDEX `IX_Libro_Titulo` (`Titulo`)
) ENGINE = InnoDB;

-- Tabla Prestamo (línea 39)
CREATE TABLE IF NOT EXISTS `Prestamo` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `LibroId` INT NOT NULL,
    `SocioId` INT NOT NULL,
    `FechaPrestamo` DATE NOT NULL DEFAULT (CURRENT_DATE),
    `FechaDevolucion` DATE NULL,
    `Estado` VARCHAR(15) NOT NULL DEFAULT 'PRESTADO',
    CONSTRAINT `PK_Prestamo` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Prestamo_Estado` CHECK (`Estado` IN ('PRESTADO', 'DEVUELTO', 'ATRASADO')),
    CONSTRAINT `FK_Prestamo_Libro_LibroId` FOREIGN KEY (`LibroId`) REFERENCES `Libro` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_Prestamo_Socio_SocioId` FOREIGN KEY (`SocioId`) REFERENCES `Socio` (`Id`) ON DELETE CASCADE,
    INDEX `IX_Prestamo_Socio_Fecha` (`SocioId`, `FechaPrestamo`)
) ENGINE = InnoDB;

SET FOREIGN_KEY_CHECKS = 1;
