-- Apply after the initial schema. Grant the service account SELECT/INSERT/DELETE
-- on both new tables. Private items use server_id=0 and keep the selected text.
ALTER TABLE disc_pending MODIFY excerpt TEXT NOT NULL;
CREATE TABLE IF NOT EXISTS disc_dm_route (
    sender BIGINT UNSIGNED PRIMARY KEY,
    owner BIGINT UNSIGNED NOT NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS disc_dm_invite (
    digest BINARY(32) PRIMARY KEY,
    owner BIGINT UNSIGNED NOT NULL,
    expires DATETIME(6) NOT NULL,
    INDEX (expires)
) ENGINE=InnoDB;
