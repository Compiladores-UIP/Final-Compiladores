-- =====================================================================
-- Script MySQL generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: Empresa — Departamentos, empleados, proyectos y asignaciones
-- Tablas: 4 · Relaciones: 6 · Índices: 1
-- Orden de creación: Departamento, Empleado, Proyecto, Asignacion
-- =====================================================================

CREATE DATABASE IF NOT EXISTS `Empresa` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `Empresa`;

-- Permite crear las llaves foráneas sin importar el orden de las tablas.
SET FOREIGN_KEY_CHECKS = 0;

-- Tabla Departamento (línea 7)
CREATE TABLE IF NOT EXISTS `Departamento` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Nombre` VARCHAR(80) NOT NULL,
    `Presupuesto` DECIMAL(14, 2) NULL DEFAULT 0,
    `JefeId` INT NULL,
    CONSTRAINT `PK_Departamento` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Departamento_Nombre` UNIQUE (`Nombre`),
    CONSTRAINT `CK_Departamento_Presupuesto` CHECK (`Presupuesto` >= 0),
    CONSTRAINT `FK_Departamento_Empleado_JefeId` FOREIGN KEY (`JefeId`) REFERENCES `Empleado` (`Id`) ON DELETE SET NULL
) ENGINE = InnoDB;

-- Tabla Empleado (línea 14)
CREATE TABLE IF NOT EXISTS `Empleado` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Cedula` VARCHAR(20) NOT NULL,
    `Nombre` VARCHAR(100) NOT NULL,
    `Salario` DECIMAL(10, 2) NOT NULL,
    `FechaIngreso` DATE NOT NULL,
    `DepartamentoId` INT NOT NULL,
    `SupervisorId` INT NULL,
    CONSTRAINT `PK_Empleado` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Empleado_Cedula` UNIQUE (`Cedula`),
    CONSTRAINT `CK_Empleado_Salario` CHECK (`Salario` > 0),
    CONSTRAINT `FK_Empleado_Departamento_DepartamentoId` FOREIGN KEY (`DepartamentoId`) REFERENCES `Departamento` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Empleado_Empleado_SupervisorId` FOREIGN KEY (`SupervisorId`) REFERENCES `Empleado` (`Id`),
    INDEX `IX_Empleado_Nombre` (`Nombre`)
) ENGINE = InnoDB;

-- Tabla Proyecto (línea 24)
CREATE TABLE IF NOT EXISTS `Proyecto` (
    `Id` BIGINT NOT NULL AUTO_INCREMENT,
    `Nombre` VARCHAR(120) NOT NULL,
    `Estado` VARCHAR(12) NOT NULL DEFAULT 'PLANIFICADO',
    `DepartamentoId` INT NOT NULL,
    CONSTRAINT `PK_Proyecto` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Proyecto_Estado` CHECK (`Estado` IN ('PLANIFICADO', 'EN_CURSO', 'CERRADO')),
    CONSTRAINT `FK_Proyecto_Departamento_DepartamentoId` FOREIGN KEY (`DepartamentoId`) REFERENCES `Departamento` (`Id`)
) ENGINE = InnoDB;

-- Tabla Asignacion (línea 31)
CREATE TABLE IF NOT EXISTS `Asignacion` (
    `EmpleadoId` INT NOT NULL,
    `ProyectoId` BIGINT NOT NULL,
    `Horas` INT NOT NULL DEFAULT 0,
    CONSTRAINT `PK_Asignacion` PRIMARY KEY (`EmpleadoId`, `ProyectoId`),
    CONSTRAINT `CK_Asignacion_Horas` CHECK (`Horas` BETWEEN 0 AND 60),
    CONSTRAINT `FK_Asignacion_Empleado_EmpleadoId` FOREIGN KEY (`EmpleadoId`) REFERENCES `Empleado` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_Asignacion_Proyecto_ProyectoId` FOREIGN KEY (`ProyectoId`) REFERENCES `Proyecto` (`Id`) ON DELETE CASCADE
) ENGINE = InnoDB;

SET FOREIGN_KEY_CHECKS = 1;
