CREATE TABLE IF NOT EXISTS definitions (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  name TEXT NOT NULL COLLATE NOCASE UNIQUE,
  route TEXT NOT NULL UNIQUE,
  source TEXT NOT NULL,
  version INTEGER NOT NULL DEFAULT 1,
  status TEXT NOT NULL DEFAULT 'Borrador',
  published_compilation_id INTEGER,
  updated_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ','now'))
);
CREATE TABLE IF NOT EXISTS sources (
  resource_id INTEGER NOT NULL REFERENCES definitions(id) ON DELETE CASCADE,
  version INTEGER NOT NULL,
  source TEXT NOT NULL,
  created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ','now')),
  PRIMARY KEY (resource_id, version)
);
CREATE TRIGGER IF NOT EXISTS definition_source_initial AFTER INSERT ON definitions
BEGIN INSERT INTO sources(resource_id, version, source) VALUES (NEW.id, NEW.version, NEW.source); END;
CREATE TRIGGER IF NOT EXISTS definition_source_revision AFTER UPDATE OF version ON definitions
WHEN NEW.version <> OLD.version
BEGIN INSERT INTO sources(resource_id, version, source) VALUES (NEW.id, NEW.version, NEW.source); END;
CREATE TABLE IF NOT EXISTS compilations (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  resource_id INTEGER NOT NULL REFERENCES definitions(id) ON DELETE CASCADE,
  source_version INTEGER NOT NULL,
  source TEXT NOT NULL,
  state TEXT NOT NULL,
  diagnostics TEXT NOT NULL,
  result TEXT CHECK (result IS NULL OR json_valid(result)),
  created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ','now'))
);
CREATE INDEX IF NOT EXISTS compilations_resource ON compilations(resource_id, id);
CREATE TRIGGER IF NOT EXISTS publish_compilation AFTER INSERT ON compilations WHEN NEW.state = 'Completada'
BEGIN
  UPDATE definitions SET published_compilation_id=NEW.id,status='Compilado',updated_at=NEW.created_at
  WHERE id=NEW.resource_id AND version=NEW.source_version;
END;
CREATE TABLE IF NOT EXISTS records (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  resource_id INTEGER NOT NULL REFERENCES definitions(id),
  data TEXT NOT NULL CHECK (json_valid(data))
);
CREATE INDEX IF NOT EXISTS records_resource ON records(resource_id, id);
CREATE TABLE IF NOT EXISTS write_limits (bucket TEXT PRIMARY KEY, hits INTEGER NOT NULL);
INSERT OR IGNORE INTO definitions(name, route, source) VALUES ('Producto','/api/productos', 'RECURSO Producto {
  id: entero
  nombre: texto
  precio: decimal
  stock: entero
  activo: booleano
}

OPERACIONES { GET POST PUT DELETE }');
