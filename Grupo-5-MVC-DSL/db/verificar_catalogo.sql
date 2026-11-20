USE [mvc_dsl_catalogo];
GO
SELECT DB_NAME() AS base, CONVERT(nvarchar(128), SERVERPROPERTY('ProductVersion')) AS version_motor;
SELECT version_num FROM dbo.alembic_version;
SELECT SCHEMA_NAME(schema_id) AS esquema, name AS tabla FROM sys.tables ORDER BY name;
SELECT name AS fk, OBJECT_NAME(parent_object_id) AS tabla_hija,
       OBJECT_NAME(referenced_object_id) AS tabla_padre, delete_referential_action_desc AS borrado
FROM sys.foreign_keys ORDER BY name;
SELECT p.id AS proyecto_id, v.id AS fuente_id, c.id AS compilacion_id
FROM dbo.cat_proyecto AS p
JOIN dbo.cat_fuente_version AS v ON v.proyecto_id = p.id
JOIN dbo.cat_compilacion AS c ON c.fuente_id = v.id
ORDER BY c.id;
