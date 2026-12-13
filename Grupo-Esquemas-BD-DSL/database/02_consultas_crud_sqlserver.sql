/* =====================================================================
   Operaciones CRUD sobre la base de datos de la aplicación (SQL Server)
   Proyecto Final de Compiladores · Ana Vallarino y Joshimar Osorio
   Son las mismas operaciones que la aplicación hace con Entity Framework Core.
   Requiere haber ejecutado antes 01_crear_bd_sqlserver.sql.
   ===================================================================== */
USE [CompiladorEsquemasBD];
GO

-- CREATE: registrar un esquema escrito en EsquemaDSL
INSERT INTO [EsquemasBD] (Nombre, Descripcion, Autor, CodigoFuente)
VALUES (N'Tienda SQL', N'Esquema creado desde SQL', N'Ana Vallarino',
        N'BASEDATOS Tienda
TABLA Cliente {
    Id: ENTERO PK AUTOINCREMENTO
    Email: TEXTO(150) NO_NULO UNICO
}');

-- CREATE: registrar una compilación del esquema y una tabla generada
INSERT INTO [Compilaciones] (EsquemaBDId, Exitosa, NombreBaseDatos, CantidadTokens, CantidadErrores,
       CantidadAdvertencias, CantidadTablas, CantidadRelaciones, CantidadRestricciones, CantidadIndices,
       DuracionMs, EjecucionValidada, CodigoFuente, MotorScript)
SELECT Id, 1, N'Tienda', 20, 0, 0, 1, 0, 3, 0, 1.5, 1, CodigoFuente, N'SQL Server'
FROM [EsquemasBD] WHERE Nombre = N'Tienda SQL';

INSERT INTO [TablasGeneradas] (CompilacionId, Nombre, Columnas, LlavePrimaria, LlavesForaneas, Restricciones)
VALUES (SCOPE_IDENTITY(), N'Cliente', 2, N'Id', 0, 3);

UPDATE [EsquemasBD] SET Estado = N'Exitosa', UltimaCompilacion = SYSDATETIME()
WHERE Nombre = N'Tienda SQL';

-- READ: esquemas con la cantidad de compilaciones y la última fecha
SELECT e.Id, e.Nombre, e.Estado, COUNT(c.Id) AS Compilaciones, MAX(c.Fecha) AS UltimaCompilacion
FROM [EsquemasBD] e
LEFT JOIN [Compilaciones] c ON c.EsquemaBDId = e.Id
GROUP BY e.Id, e.Nombre, e.Estado
ORDER BY e.Nombre;

-- READ: tablas generadas por la última compilación exitosa de cada esquema
SELECT e.Nombre AS Esquema, t.Nombre AS Tabla, t.Columnas, t.LlavePrimaria, t.LlavesForaneas, t.Referencias
FROM [TablasGeneradas] t
JOIN [Compilaciones] c ON c.Id = t.CompilacionId
JOIN [EsquemasBD] e ON e.Id = c.EsquemaBDId
WHERE c.Id IN (SELECT MAX(Id) FROM [Compilaciones] WHERE Exitosa = 1 GROUP BY EsquemaBDId)
ORDER BY e.Nombre, t.Id;

-- READ: porcentaje de compilaciones exitosas
SELECT COUNT(*) AS Total,
       SUM(CASE WHEN Exitosa = 1 THEN 1 ELSE 0 END) AS Exitosas,
       CAST(100.0 * SUM(CASE WHEN Exitosa = 1 THEN 1 ELSE 0 END) / NULLIF(COUNT(*), 0) AS DECIMAL(5, 1)) AS PorcentajeExito
FROM [Compilaciones];

-- UPDATE: modificar la descripción
UPDATE [EsquemasBD]
SET Descripcion = N'Descripción actualizada', FechaModificacion = SYSDATETIME()
WHERE Nombre = N'Tienda SQL';

-- Restricciones en acción (cada una debe fallar):
-- INSERT INTO [EsquemasBD] (Nombre, CodigoFuente) VALUES (N'Tienda SQL', N'x');                 -- UNIQUE
-- UPDATE [EsquemasBD] SET Estado = N'Desconocido' WHERE Nombre = N'Tienda SQL';                 -- CHECK
-- INSERT INTO [TablasGeneradas] (CompilacionId, Nombre, Columnas, LlavePrimaria, LlavesForaneas, Restricciones)
--     VALUES (99999, N'X', 1, N'Id', 0, 0);                                                     -- FOREIGN KEY

-- DELETE: elimina el esquema y, en cascada, sus compilaciones y tablas generadas
DELETE FROM [EsquemasBD] WHERE Nombre = N'Tienda SQL';
GO
