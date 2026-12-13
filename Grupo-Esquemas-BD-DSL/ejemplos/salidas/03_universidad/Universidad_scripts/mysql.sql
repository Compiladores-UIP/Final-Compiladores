-- =====================================================================
-- Script MySQL generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Universidad — Facultades, profesores, cursos, estudiantes y matrículas
-- Tablas: 5 · Relaciones: 5 · Índices: 1
-- Orden de creación: Facultad, Estudiante, Profesor, Curso, Matricula
-- =====================================================================

CREATE DATABASE IF NOT EXISTS `Universidad` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `Universidad`;

-- Permite crear las llaves foráneas sin importar el orden de las tablas.
SET FOREIGN_KEY_CHECKS = 0;

-- Tabla Facultad (línea 7)
CREATE TABLE IF NOT EXISTS `Facultad` (
    `Codigo` CHAR(4) NOT NULL,
    `Nombre` VARCHAR(100) NOT NULL,
    CONSTRAINT `PK_Facultad` PRIMARY KEY (`Codigo`),
    CONSTRAINT `UQ_Facultad_Nombre` UNIQUE (`Nombre`)
) ENGINE = InnoDB;

-- Tabla Estudiante (línea 29)
CREATE TABLE IF NOT EXISTS `Estudiante` (
    `Id` CHAR(36) NOT NULL,
    `Carnet` VARCHAR(12) NOT NULL,
    `Nombre` VARCHAR(100) NOT NULL,
    `FechaNacimiento` DATE NOT NULL,
    `Promedio` DOUBLE NULL,
    CONSTRAINT `PK_Estudiante` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Estudiante_Carnet` UNIQUE (`Carnet`),
    CONSTRAINT `CK_Estudiante_Promedio` CHECK (`Promedio` BETWEEN 0 AND 100)
) ENGINE = InnoDB;

-- Tabla Profesor (línea 12)
CREATE TABLE IF NOT EXISTS `Profesor` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Nombre` VARCHAR(100) NOT NULL,
    `Correo` VARCHAR(150) NOT NULL,
    `FacultadCodigo` CHAR(4) NOT NULL,
    CONSTRAINT `PK_Profesor` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Profesor_Correo` UNIQUE (`Correo`),
    CONSTRAINT `FK_Profesor_Facultad_FacultadCodigo` FOREIGN KEY (`FacultadCodigo`) REFERENCES `Facultad` (`Codigo`)
) ENGINE = InnoDB;

-- Tabla Curso (línea 19)
CREATE TABLE IF NOT EXISTS `Curso` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Codigo` VARCHAR(10) NOT NULL,
    `Nombre` VARCHAR(120) NOT NULL,
    `Creditos` INT NOT NULL,
    `Descripcion` LONGTEXT NULL,
    `ProfesorId` INT NULL,
    `PrerrequisitoId` INT NULL,
    CONSTRAINT `PK_Curso` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Curso_Codigo` UNIQUE (`Codigo`),
    CONSTRAINT `CK_Curso_Creditos` CHECK (`Creditos` BETWEEN 1 AND 6),
    CONSTRAINT `FK_Curso_Profesor_ProfesorId` FOREIGN KEY (`ProfesorId`) REFERENCES `Profesor` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_Curso_Curso_PrerrequisitoId` FOREIGN KEY (`PrerrequisitoId`) REFERENCES `Curso` (`Id`)
) ENGINE = InnoDB;

-- Tabla Matricula (línea 38)
CREATE TABLE IF NOT EXISTS `Matricula` (
    `EstudianteId` CHAR(36) NOT NULL,
    `CursoId` INT NOT NULL,
    `Periodo` VARCHAR(10) NOT NULL,
    `Nota` DECIMAL(5, 2) NULL,
    `FechaMatricula` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT `PK_Matricula` PRIMARY KEY (`EstudianteId`, `CursoId`, `Periodo`),
    CONSTRAINT `CK_Matricula_Nota` CHECK (`Nota` BETWEEN 0 AND 100),
    CONSTRAINT `FK_Matricula_Estudiante_EstudianteId` FOREIGN KEY (`EstudianteId`) REFERENCES `Estudiante` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_Matricula_Curso_CursoId` FOREIGN KEY (`CursoId`) REFERENCES `Curso` (`Id`) ON DELETE CASCADE,
    INDEX `IX_Matricula_Periodo` (`Periodo`)
) ENGINE = InnoDB;

SET FOREIGN_KEY_CHECKS = 1;
