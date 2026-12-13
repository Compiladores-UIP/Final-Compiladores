-- =====================================================================
-- Script MySQL generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: MiBaseDatos
-- Tablas: 2 · Relaciones: 1 · Índices: 0
-- Orden de creación: Rol, Usuario
-- =====================================================================

CREATE DATABASE IF NOT EXISTS `MiBaseDatos` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `MiBaseDatos`;

-- Permite crear las llaves foráneas sin importar el orden de las tablas.
SET FOREIGN_KEY_CHECKS = 0;

-- Tabla Rol (línea 9)
CREATE TABLE IF NOT EXISTS `Rol` (
    `Id` INT NOT NULL,
    `Nombre` VARCHAR(255) NULL,
    CONSTRAINT `PK_Rol` PRIMARY KEY (`Id`)
) ENGINE = InnoDB;

-- Tabla Usuario (línea 2)
CREATE TABLE IF NOT EXISTS `Usuario` (
    `Id` INT NOT NULL,
    `Nombre` VARCHAR(255) NULL,
    `Email` VARCHAR(255) NULL,
    `RolId` INT NULL,
    CONSTRAINT `PK_Usuario` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Usuario_Email` UNIQUE (`Email`),
    CONSTRAINT `FK_Usuario_Rol_RolId` FOREIGN KEY (`RolId`) REFERENCES `Rol` (`Id`)
) ENGINE = InnoDB;

SET FOREIGN_KEY_CHECKS = 1;
