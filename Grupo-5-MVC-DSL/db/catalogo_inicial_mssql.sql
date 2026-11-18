BEGIN TRANSACTION;

CREATE TABLE alembic_version (
    version_num VARCHAR(32) NOT NULL, 
    CONSTRAINT alembic_version_pkc PRIMARY KEY (version_num)
);

GO

-- Running upgrade  -> catalogo_0001

CREATE TABLE cat_usuario (
    id INTEGER NOT NULL IDENTITY, 
    usuario NVARCHAR(64) NOT NULL, 
    password_hash VARCHAR(255) NOT NULL, 
    rol VARCHAR(20) NOT NULL, 
    activo BIT NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT uq_cat_usuario_nombre UNIQUE (usuario), 
    CONSTRAINT ck_cat_usuario_rol CHECK (rol IN ('Administrador', 'Operador'))
);

GO

CREATE TABLE cat_proyecto (
    id INTEGER NOT NULL IDENTITY, 
    nombre NVARCHAR(120) NOT NULL, 
    creado DATETIME2 NOT NULL, 
    actualizado DATETIME2 NOT NULL, 
    estado VARCHAR(20) NOT NULL, 
    version_actual INTEGER NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT ck_cat_proyecto_estado CHECK (estado IN ('borrador', 'con_historial'))
);

GO

CREATE TABLE cat_fuente_version (
    id INTEGER NOT NULL IDENTITY, 
    proyecto_id INTEGER NOT NULL, 
    numero INTEGER NOT NULL, 
    texto NVARCHAR(max) NOT NULL, 
    sha256 VARCHAR(64) NOT NULL, 
    creado DATETIME2 NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT fk_cat_fuente_proyecto FOREIGN KEY(proyecto_id) REFERENCES cat_proyecto (id), 
    CONSTRAINT uq_cat_fuente_version UNIQUE (proyecto_id, numero)
);

GO

CREATE TABLE cat_compilacion (
    id INTEGER NOT NULL IDENTITY, 
    fuente_id INTEGER NOT NULL, 
    carpeta VARCHAR(32) NOT NULL, 
    estado VARCHAR(12) NOT NULL, 
    fase VARCHAR(24) NOT NULL, 
    iniciada DATETIME2 NOT NULL, 
    finalizada DATETIME2 NULL, 
    inspeccion_json NVARCHAR(max) NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT fk_cat_compilacion_fuente FOREIGN KEY(fuente_id) REFERENCES cat_fuente_version (id), 
    CONSTRAINT uq_cat_compilacion_carpeta UNIQUE (carpeta), 
    CONSTRAINT ck_cat_compilacion_estado CHECK (estado IN ('en_proceso', 'exito', 'error'))
);

GO

CREATE INDEX ix_cat_compilacion_fuente_id ON cat_compilacion (fuente_id);

GO

CREATE TABLE cat_diagnostico (
    id INTEGER NOT NULL IDENTITY, 
    compilacion_id INTEGER NOT NULL, 
    fase VARCHAR(24) NOT NULL, 
    codigo VARCHAR(40) NOT NULL, 
    mensaje NVARCHAR(max) NOT NULL, 
    linea INTEGER NULL, 
    columna INTEGER NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT fk_cat_diagnostico_compilacion FOREIGN KEY(compilacion_id) REFERENCES cat_compilacion (id)
);

GO

CREATE INDEX ix_cat_diagnostico_compilacion_id ON cat_diagnostico (compilacion_id);

GO

CREATE TABLE cat_artefacto (
    id INTEGER NOT NULL IDENTITY, 
    compilacion_id INTEGER NOT NULL, 
    ruta NVARCHAR(360) NOT NULL, 
    tamano INTEGER NOT NULL, 
    sha256 VARCHAR(64) NOT NULL, 
    PRIMARY KEY (id), 
    CONSTRAINT fk_cat_artefacto_compilacion FOREIGN KEY(compilacion_id) REFERENCES cat_compilacion (id), 
    CONSTRAINT uq_cat_artefacto_ruta UNIQUE (compilacion_id, ruta)
);

GO

INSERT INTO alembic_version (version_num) OUTPUT inserted.version_num VALUES ('catalogo_0001');

GO

COMMIT;

GO

