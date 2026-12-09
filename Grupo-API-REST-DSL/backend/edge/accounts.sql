ALTER TABLE definitions ADD COLUMN owner_id INTEGER NOT NULL DEFAULT 0;
CREATE INDEX IF NOT EXISTS definitions_owner ON definitions(owner_id,id);

CREATE TABLE IF NOT EXISTS accounts (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  email TEXT NOT NULL COLLATE NOCASE UNIQUE,
  verified_at INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS mail_challenges (
  id TEXT PRIMARY KEY,
  email TEXT NOT NULL,
  code_hash TEXT NOT NULL,
  attempts INTEGER NOT NULL DEFAULT 0,
  expires_at INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS credentials (
  token_hash TEXT PRIMARY KEY,
  account_id INTEGER NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
  kind TEXT NOT NULL CHECK (kind IN ('session','api')),
  expires_at INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS credentials_account ON credentials(account_id,kind);
CREATE UNIQUE INDEX IF NOT EXISTS one_api_key ON credentials(account_id) WHERE kind='api';
CREATE TABLE IF NOT EXISTS account_limits (
  bucket TEXT PRIMARY KEY,
  hits INTEGER NOT NULL,
  expires_at INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS account_limits_expiry ON account_limits(expires_at);
