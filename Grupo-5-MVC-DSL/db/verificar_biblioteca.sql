USE [mvc_dsl_biblioteca];
GO
SELECT DB_NAME() AS base, CONVERT(nvarchar(128), SERVERPROPERTY('ProductVersion')) AS version_motor;
SELECT version_num FROM dbo.alembic_version;
SELECT SCHEMA_NAME(schema_id) AS esquema, name AS tabla FROM sys.tables ORDER BY name;
SELECT name AS fk, OBJECT_NAME(parent_object_id) AS tabla_hija,
       OBJECT_NAME(referenced_object_id) AS tabla_padre, delete_referential_action_desc AS borrado
FROM sys.foreign_keys ORDER BY name;
SELECT l.id AS libro_id, l.titulo, l.precio, l.disponible, a.id AS autor_id, a.nombre AS autor
FROM dbo.libro AS l JOIN dbo.autor AS a ON a.id = l.autor_id
ORDER BY a.id, l.id;
