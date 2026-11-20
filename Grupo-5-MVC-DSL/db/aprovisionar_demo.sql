-- Ejecutar en una instancia local o exclusiva de demostración.
USE [master];
GO
IF DB_ID(N'mvc_dsl_catalogo') IS NULL EXEC(N'CREATE DATABASE [mvc_dsl_catalogo]');
IF DB_ID(N'mvc_dsl_biblioteca') IS NULL EXEC(N'CREATE DATABASE [mvc_dsl_biblioteca]');
IF DB_ID(N'mvc_dsl_test_catalogo') IS NULL EXEC(N'CREATE DATABASE [mvc_dsl_test_catalogo]');
IF DB_ID(N'mvc_dsl_test_mvc') IS NULL EXEC(N'CREATE DATABASE [mvc_dsl_test_mvc]');
GO
