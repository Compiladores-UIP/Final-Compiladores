-- =====================================================================
-- Script MySQL generado por CompiladorEsquemasBD (EsquemaDSL)
-- Base de datos: CompiladorEsquemasBD — Esquemas EsquemaDSL, historial de compilaciones y tablas generadas
-- Tablas: 3 · Relaciones: 2 · Índices: 2
-- Orden de creación: EsquemasBD, Compilaciones, TablasGeneradas
-- =====================================================================

CREATE DATABASE IF NOT EXISTS `CompiladorEsquemasBD` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `CompiladorEsquemasBD`;

-- Permite crear las llaves foráneas sin importar el orden de las tablas.
SET FOREIGN_KEY_CHECKS = 0;

-- Tabla EsquemasBD (línea 12)
CREATE TABLE IF NOT EXISTS `EsquemasBD` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `Nombre` VARCHAR(100) NOT NULL,
    `Descripcion` VARCHAR(500) NULL,
    `Autor` VARCHAR(100) NULL,
    `CodigoFuente` LONGTEXT NOT NULL,
    `Estado` VARCHAR(20) NOT NULL DEFAULT 'Sin compilar',
    `FechaCreacion` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `FechaModificacion` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `UltimaCompilacion` DATETIME NULL,
    CONSTRAINT `PK_EsquemasBD` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_EsquemasBD_Nombre` UNIQUE (`Nombre`),
    CONSTRAINT `CK_EsquemasBD_Estado` CHECK (`Estado` IN ('Sin compilar', 'Exitosa', 'Con advertencias', 'Con errores'))
) ENGINE = InnoDB;

-- Tabla Compilaciones (línea 26)
CREATE TABLE IF NOT EXISTS `Compilaciones` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `EsquemaBDId` INT NOT NULL,
    `Fecha` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `Exitosa` BOOLEAN NOT NULL,
    `NombreBaseDatos` VARCHAR(100) NOT NULL,
    `CantidadTokens` INT NOT NULL,
    `CantidadErrores` INT NOT NULL,
    `CantidadAdvertencias` INT NOT NULL,
    `CantidadTablas` INT NOT NULL,
    `CantidadRelaciones` INT NOT NULL,
    `CantidadRestricciones` INT NOT NULL,
    `CantidadIndices` INT NOT NULL,
    `DuracionMs` DOUBLE NOT NULL,
    `EjecucionValidada` BOOLEAN NULL,
    `CodigoFuente` LONGTEXT NOT NULL,
    `ScriptGenerado` LONGTEXT NULL,
    `MotorScript` VARCHAR(20) NULL,
    `Mensajes` LONGTEXT NULL,
    CONSTRAINT `PK_Compilaciones` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Compilaciones_CantidadTokens` CHECK (`CantidadTokens` >= 0),
    CONSTRAINT `CK_Compilaciones_CantidadErrores` CHECK (`CantidadErrores` >= 0),
    CONSTRAINT `CK_Compilaciones_CantidadAdvertencias` CHECK (`CantidadAdvertencias` >= 0),
    CONSTRAINT `CK_Compilaciones_CantidadTablas` CHECK (`CantidadTablas` >= 0),
    CONSTRAINT `CK_Compilaciones_CantidadRelaciones` CHECK (`CantidadRelaciones` >= 0),
    CONSTRAINT `CK_Compilaciones_CantidadRestricciones` CHECK (`CantidadRestricciones` >= 0),
    CONSTRAINT `CK_Compilaciones_CantidadIndices` CHECK (`CantidadIndices` >= 0),
    CONSTRAINT `FK_Compilaciones_EsquemasBD_EsquemaBDId` FOREIGN KEY (`EsquemaBDId`) REFERENCES `EsquemasBD` (`Id`) ON DELETE CASCADE,
    INDEX `IX_Compilaciones_EsquemaBDId` (`EsquemaBDId`)
) ENGINE = InnoDB;

-- Tabla TablasGeneradas (línea 48)
CREATE TABLE IF NOT EXISTS `TablasGeneradas` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `CompilacionId` INT NOT NULL,
    `Nombre` VARCHAR(100) NOT NULL,
    `Columnas` INT NOT NULL,
    `LlavePrimaria` VARCHAR(300) NOT NULL,
    `LlavesForaneas` INT NOT NULL,
    `Restricciones` INT NOT NULL,
    `Referencias` VARCHAR(500) NULL,
    CONSTRAINT `PK_TablasGeneradas` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_TablasGeneradas_Columnas` CHECK (`Columnas` > 0),
    CONSTRAINT `CK_TablasGeneradas_LlavesForaneas` CHECK (`LlavesForaneas` >= 0),
    CONSTRAINT `CK_TablasGeneradas_Restricciones` CHECK (`Restricciones` >= 0),
    CONSTRAINT `FK_TablasGeneradas_Compilaciones_CompilacionId` FOREIGN KEY (`CompilacionId`) REFERENCES `Compilaciones` (`Id`) ON DELETE CASCADE,
    INDEX `IX_TablasGeneradas_CompilacionId` (`CompilacionId`)
) ENGINE = InnoDB;

SET FOREIGN_KEY_CHECKS = 1;
