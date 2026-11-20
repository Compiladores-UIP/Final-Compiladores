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

CREATE TABLE categoria (
    id INTEGER NOT NULL IDENTITY, 
    nombre NVARCHAR(80) NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT uq_categoria_nombre UNIQUE (nombre)
);

GO

CREATE TABLE producto (
    id INTEGER NOT NULL IDENTITY, 
    sku NVARCHAR(32) NOT NULL, 
    descripcion NVARCHAR(200) NULL, 
    existencias INTEGER NOT NULL, 
    categoria_id INTEGER NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT uq_producto_sku UNIQUE (sku), 
    CONSTRAINT fk_producto_categoria_id FOREIGN KEY(categoria_id) REFERENCES categoria (id) ON DELETE NO ACTION
);

GO

INSERT INTO alembic_version (version_num) OUTPUT inserted.version_num VALUES ('0001');

GO

COMMIT;

GO

