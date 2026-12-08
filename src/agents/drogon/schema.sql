-- Drogon's SQLite schema (F01-T07).
--
-- Single source of the tables that the API (src/api, Phase 02) reads and writes: the API uses
-- this file in tests and never creates tables in production. Drogon applies it
-- in the first step of each cycle, with Db.apply_schema (execScript, one
-- transaction). Everything is idempotent: CREATE ... IF NOT EXISTS.
--
-- Conventions:
-- - Dates in ISO 8601 UTC text with Z and second precision, always 20
--   characters (YYYY-MM-DDTHH:MM:SSZ, the format of MHL's time.now()). With
--   fixed width, the text order is the time order, and the reservation compares
--   reserved_until as text. In command, written by the API (C#) and by
--   Drogon (MHL), the format is checked by CHECK.
-- - JSON in columns of type JSON (mhl.data.sqlite returns these columns
--   as objects), checked by json_valid or json_type when the column is part of the
--   contract. The comparisons with json_type use IS: the json_type of a
--   missing path is NULL, and a CHECK with NULL passes.
-- - Booleans in INTEGER 0 or 1.
-- - No FOREIGN KEY: enforcement depends on PRAGMA foreign_keys on each
--   connection (MHL and .NET), and the catalog is rewritten on each commit, while
--   command and attempt keep the history of automations that may leave it.
--   The relations live in the column names (<table>_id).
-- - The names and values of command follow doc/openapi.yaml (Execution schema).

-- Execution profiles listed in the index (dracarys.json at the monorepo root)
-- of the available version; id is the key of the profile in the index.
CREATE TABLE IF NOT EXISTS profile (
    id               TEXT PRIMARY KEY,
    os               TEXT NOT NULL,                  -- linux or windows
    os_version       TEXT,
    architecture     TEXT NOT NULL,                  -- x86, x64 or arm64
    runtime          TEXT NOT NULL,
    build_tool       TEXT,
    requires_desktop INTEGER NOT NULL DEFAULT 0 CHECK (requires_desktop IN (0, 1)),
    definition       JSON NOT NULL CHECK (json_type(definition) IS 'object'),
    enabled          INTEGER NOT NULL DEFAULT 0 CHECK (enabled IN (0, 1))
);

-- Automations listed in the index of the available version, read from the
-- manifest (dracarys.json) at the path the index gives.
-- enabled comes from DROGON_ENABLED_AUTOMATIONS and DROGON_ENABLED_PROFILES.
CREATE TABLE IF NOT EXISTS automation (
    id             TEXT PRIMARY KEY,
    profile_id     TEXT NOT NULL,
    kind           TEXT NOT NULL,                    -- console or winforms
    path           TEXT NOT NULL,                    -- folder of the manifest in the monorepo
    manifest       JSON NOT NULL CHECK (json_type(manifest) IS 'object'),
    enabled        INTEGER NOT NULL DEFAULT 0 CHECK (enabled IN (0, 1)),
    source_version TEXT NOT NULL                     -- commit the manifest was read from
);

-- A single row: the commit of the loaded catalog. Without it, the API answers
-- 503 CATALOG_UNAVAILABLE. A commit without a valid index never gets here: the
-- previous catalog stays. The column is called commit_sha because COMMIT is
-- an SQLite reserved word.
CREATE TABLE IF NOT EXISTS catalog (
    id         INTEGER PRIMARY KEY CHECK (id = 1),
    commit_sha TEXT NOT NULL,
    loaded_at  TEXT NOT NULL
);

-- Execution and validation commands: Drogon's queue and the state that the API
-- returns in GET /v1/executions/{id}.
CREATE TABLE IF NOT EXISTS command (
    -- Identification.
    id                   TEXT PRIMARY KEY,
    operation            TEXT NOT NULL,
    automation_id        TEXT NOT NULL,
    origin               TEXT NOT NULL,
    status               TEXT NOT NULL DEFAULT 'pending',

    -- Input. idempotency_key is the Idempotency-Key header (1 to 128
    -- characters), unique per operation; content_hash is the SHA-256 in
    -- hexadecimal of the canonicalized body; key_expires_at closes the
    -- retention window. After it, the API clears the key before reusing it.
    parameters           JSON NOT NULL DEFAULT '{}',
    idempotency_key      TEXT,
    content_hash         TEXT,
    key_expires_at       TEXT,

    -- Dates.
    created_at           TEXT NOT NULL,
    started_at           TEXT,
    finished_at          TEXT,

    -- Execution. reserved_until is the reservation deadline: a running command
    -- with an expired deadline is orphaned. executed_version is the full SHA or the id of the
    -- candidate. issue_number is the issue opened by Drogon for the failure or,
    -- in the validation, the issue that the candidate fixes.
    attempts             INTEGER NOT NULL DEFAULT 0,
    reserved_until       TEXT,
    executed_version     TEXT,
    candidate_version_id TEXT,
    profile_id           TEXT,
    issue_number         INTEGER,

    -- Output. result follows ExecutionResult from the OpenAPI (summary,
    -- exit_code, data, failure {code, message}, issue_url).
    result               JSON,
    failure_class        TEXT,

    CONSTRAINT command_operation CHECK (operation IN ('executions', 'validations')),
    -- manual comes from POST /v1/executions and validation from POST
    -- /v1/internal/validations: Drogon has no schedule of its own.
    CONSTRAINT command_origin CHECK (origin IN ('manual', 'validation')),
    CONSTRAINT command_origin_of_operation CHECK ((operation = 'validations') = (origin = 'validation')),
    CONSTRAINT command_status CHECK (status IN ('pending', 'running', 'succeeded', 'failed')),
    CONSTRAINT command_parameters CHECK (json_type(parameters) IS 'object'),
    CONSTRAINT command_key CHECK (idempotency_key IS NULL OR (length(idempotency_key) BETWEEN 1 AND 128 AND content_hash IS NOT NULL AND key_expires_at IS NOT NULL)),
    CONSTRAINT command_attempts CHECK (attempts >= 0),
    CONSTRAINT command_reservation CHECK (status <> 'running' OR reserved_until IS NOT NULL),
    CONSTRAINT command_terminal CHECK ((status IN ('succeeded', 'failed')) = (finished_at IS NOT NULL) AND (status NOT IN ('succeeded', 'failed') OR result IS NOT NULL)),
    CONSTRAINT command_result CHECK (result IS NULL OR json_type(result, '$.summary') IS 'text'),
    CONSTRAINT command_failure CHECK (status <> 'failed' OR (json_type(result, '$.failure.code') IS 'text' AND json_type(result, '$.failure.message') IS 'text')),
    CONSTRAINT command_validation CHECK (origin <> 'validation' OR (candidate_version_id IS NOT NULL AND profile_id IS NOT NULL AND issue_number IS NOT NULL)),
    CONSTRAINT command_issue CHECK (issue_number IS NULL OR issue_number >= 1),
    CONSTRAINT command_failure_class CHECK (failure_class IS NULL OR (status = 'failed' AND failure_class IN ('transient', 'fixable', 'no_action'))),
    CONSTRAINT command_dates CHECK (
        created_at GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]T[0-9][0-9]:[0-9][0-9]:[0-9][0-9]Z'
        AND (started_at IS NULL OR started_at GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]T[0-9][0-9]:[0-9][0-9]:[0-9][0-9]Z')
        AND (finished_at IS NULL OR finished_at GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]T[0-9][0-9]:[0-9][0-9]:[0-9][0-9]Z')
        AND (reserved_until IS NULL OR reserved_until GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]T[0-9][0-9]:[0-9][0-9]:[0-9][0-9]Z')
        AND (key_expires_at IS NULL OR key_expires_at GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]T[0-9][0-9]:[0-9][0-9]:[0-9][0-9]Z')
    )
);

-- Atomic reservation (F05-T02): pending commands of the enabled automations, in
-- creation order.
CREATE INDEX IF NOT EXISTS command_queue ON command (status, automation_id, created_at);

-- Global concurrency limit and orphans: running with a valid or expired deadline.
CREATE INDEX IF NOT EXISTS command_deadline ON command (status, reserved_until);

-- Idempotency per operation (F02-T05). NULLs are distinct: commands without
-- a key do not conflict.
CREATE UNIQUE INDEX IF NOT EXISTS command_idempotency ON command (operation, idempotency_key);

-- Attempts of each command. The open attempt has no outcome; the one of an
-- orphaned command becomes interrupted.
CREATE TABLE IF NOT EXISTS attempt (
    command_id   TEXT NOT NULL,
    number       INTEGER NOT NULL CHECK (number >= 1),
    started_at   TEXT NOT NULL,
    ended_at     TEXT,
    outcome      TEXT CHECK (outcome IS NULL OR outcome IN ('succeeded', 'failed', 'interrupted')),
    failure_code TEXT,                               -- TIMEOUT, APPLICATION_UNAVAILABLE, ...
    message      TEXT,
    exit_code    INTEGER,
    PRIMARY KEY (command_id, number),
    CHECK ((outcome IS NULL) = (ended_at IS NULL))
);

-- begin: delivery (the same DDL in drogon, gendry and samwell)
-- Pending deliveries of A2A notifications to the Three-Eyed Raven (Phase 07). The
-- same notification_id (UUID v7) goes in every resend, until a terminal
-- response. operation is the A2A skill (Deliveries.operations(): RegisterIssue
-- from Drogon, OpenPullRequest from Gendry and Samwell); a2a_task, the task id
-- on the server; error, the reason for a refusal or for a 401. Dates ISO 8601
-- UTC with Z.
CREATE TABLE IF NOT EXISTS delivery (
    notification_id TEXT PRIMARY KEY,
    operation       TEXT NOT NULL CHECK (operation IN ('RegisterIssue', 'OpenPullRequest')),
    payload         JSON NOT NULL CHECK (json_type(payload) IS 'object'),
    status          TEXT NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'sent', 'terminal')),
    a2a_task        TEXT,
    attempts        INTEGER NOT NULL DEFAULT 0 CHECK (attempts >= 0),
    response        JSON CHECK (response IS NULL OR json_valid(response)),
    error           TEXT,
    created_at      TEXT NOT NULL,
    updated_at      TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS delivery_status ON delivery (status, updated_at);
-- end: delivery
