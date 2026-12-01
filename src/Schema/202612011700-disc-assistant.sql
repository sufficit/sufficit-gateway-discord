-- Purpose: tables of the Discord assistant layer (who is watched, and who is waiting for them).
-- Usage: run once against the MySQL/MariaDB database named in DiscordAssistantOptions.ConnectionString.
--        These are not telephony tables: keep them out of a realtime voip database. Sufficit runs
--        them in `intranet`, with a dedicated account limited to these two tables.
--        Additive and idempotent; no existing table is touched.
-- Last modified: 2026-12-01
--
-- Keys are Discord ids (unsigned 64-bit "snowflakes"), which already identify these records
-- globally; no surrogate key is added. Every timestamp is UTC and written by the application.

CREATE TABLE IF NOT EXISTS disc_watch (
    user_id BIGINT UNSIGNED NOT NULL COMMENT 'Discord id of the watched person',
    server_id BIGINT UNSIGNED NOT NULL COMMENT 'Discord id of a server that person runs',
    seen_at_utc DATETIME(6) NOT NULL COMMENT 'UTC time this pair was last confirmed with Discord',
    PRIMARY KEY (user_id, server_id),
    KEY ix_disc_watch_server_id (server_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci COMMENT='Discord assistant: servers each connected person runs';

CREATE TABLE IF NOT EXISTS disc_pending (
    user_id BIGINT UNSIGNED NOT NULL COMMENT 'Discord id of the person somebody is waiting for',
    message_id BIGINT UNSIGNED NOT NULL COMMENT 'Discord id of the message that mentioned or answered them',
    kind VARCHAR(16) NOT NULL COMMENT 'mention or reply',
    server_id BIGINT UNSIGNED NOT NULL COMMENT 'Discord id of the server the message was written in',
    channel_id BIGINT UNSIGNED NOT NULL COMMENT 'Discord id of the channel or thread',
    author_id BIGINT UNSIGNED NOT NULL COMMENT 'Discord id of the message author',
    author_name VARCHAR(100) NOT NULL COMMENT 'Display name of the author when the message arrived',
    excerpt VARCHAR(400) NOT NULL COMMENT 'Beginning of the message text',
    at_utc DATETIME(6) NOT NULL COMMENT 'UTC time of the message',
    PRIMARY KEY (user_id, message_id),
    KEY ix_disc_pending_user_id_at_utc (user_id, at_utc)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci COMMENT='Discord assistant: unacknowledged mentions and replies per person';
