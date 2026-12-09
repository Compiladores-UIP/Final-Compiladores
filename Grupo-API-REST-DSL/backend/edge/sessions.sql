ALTER TABLE credentials ADD COLUMN session_id TEXT;
ALTER TABLE credentials ADD COLUMN last_seen_at INTEGER;
UPDATE credentials
SET session_id = lower(hex(randomblob(16))), last_seen_at = expires_at - 86400
WHERE kind = 'session' AND session_id IS NULL;
CREATE UNIQUE INDEX IF NOT EXISTS credentials_session_id ON credentials(session_id) WHERE kind = 'session';
