-- Aplicar después de migrar. Crear logins y usuarios separados antes de asignar membresía.
-- Para cada usuario runtime ya creado, ejecutar en su BD: ALTER ROLE [mvc_runtime] ADD MEMBER [usuario_runtime];
USE [mvc_dsl_catalogo];
GO
IF DATABASE_PRINCIPAL_ID(N'mvc_runtime') IS NULL CREATE ROLE [mvc_runtime];
GRANT SELECT, INSERT ON OBJECT::dbo.cat_usuario TO [mvc_runtime];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.cat_proyecto TO [mvc_runtime];
GRANT SELECT, INSERT, DELETE ON OBJECT::dbo.cat_fuente_version TO [mvc_runtime];
GRANT SELECT, INSERT, UPDATE ON OBJECT::dbo.cat_compilacion TO [mvc_runtime];
GRANT SELECT, INSERT ON OBJECT::dbo.cat_diagnostico TO [mvc_runtime];
GRANT SELECT, INSERT ON OBJECT::dbo.cat_artefacto TO [mvc_runtime];
GO
USE [mvc_dsl_biblioteca];
GO
IF DATABASE_PRINCIPAL_ID(N'mvc_runtime') IS NULL CREATE ROLE [mvc_runtime];
GRANT SELECT, INSERT ON OBJECT::dbo.mvc_usuario TO [mvc_runtime];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.autor TO [mvc_runtime];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.libro TO [mvc_runtime];
GO
