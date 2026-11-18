BEGIN TRANSACTION;

CREATE TABLE alembic_version (
    version_num VARCHAR(32) NOT NULL, 
    CONSTRAINT alembic_version_pkc PRIMARY KEY (version_num)
);

GO

-- Running upgrade  -> 0001

CREATE TABLE mvc_usuario (
    id INTEGER NOT NULL IDENTITY, 
    nombre NVARCHAR(80) NOT NULL, 
    contrasena_hash VARCHAR(255) NOT NULL, 
    rol VARCHAR(15) NOT NULL, 
    activo BIT NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT uq_mvc_usuario_nombre UNIQUE (nombre), 
    CONSTRAINT ck_mvc_usuario_rol CHECK (rol IN ('administrador', 'operador'))
);

GO

CREATE TABLE autor (
    id INTEGER NOT NULL IDENTITY, 
    nombre NVARCHAR(120) NOT NULL, 
    correo NVARCHAR(160) NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT uq_autor_correo UNIQUE (correo)
);

GO

CREATE TABLE libro (
    id INTEGER NOT NULL IDENTITY, 
    titulo NVARCHAR(180) NOT NULL, 
    anio INTEGER NULL, 
    precio NUMERIC(10, 2) NOT NULL, 
    disponible BIT NOT NULL, 
    fecha_publicacion DATE NULL, 
    autor_id INTEGER NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT fk_libro_autor_id FOREIGN KEY(autor_id) REFERENCES autor (id) ON DELETE NO ACTION
);

GO

INSERT INTO alembic_version (version_num) OUTPUT inserted.version_num VALUES ('0001');

GO

COMMIT;

GO

