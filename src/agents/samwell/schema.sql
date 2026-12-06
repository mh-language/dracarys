-- SQLite schema of Samwell Tarly (F01-T07).
--
-- Applied by Samwell's loop (Phase 09) with Db.apply_schema
-- (execScript, one transaction). Everything is idempotent: CREATE ... IF NOT EXISTS.
--
-- Conventions (the same as the other agents):
-- - Dates in ISO 8601 UTC text with Z and second precision
--   (YYYY-MM-DDTHH:MM:SSZ), written by Db.now(). local_date is the date
--   of the cycle in the SAMWELL_TIME_ZONE time zone (YYYY-MM-DD).
-- - JSON in columns of type JSON.
-- - No FOREIGN KEY; the relations live in the column names.
-- - The reservation of the day between instances does not live here: it is the ref
--   refs/dracarys/migration/<YYYY-MM-DD> in the monorepo.

-- Migration history: one cycle per monorepo and local date, which preserves the
-- result of the previous days. automation_id and source_commit are written
-- before the assessment, and resuming on the same day reuses the row. outcome closes
-- the cycle: published, blocked (with justification and evidence), failed or
-- no_candidate. decision_kind records console or winforms.
CREATE TABLE IF NOT EXISTS cycle (
    id               INTEGER PRIMARY KEY,
    monorepo         TEXT NOT NULL,                  -- owner/repo
    local_date       TEXT NOT NULL CHECK (local_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    automation_id    TEXT,
    source_commit    TEXT,
    target_framework TEXT NOT NULL,                  -- SAMWELL_TARGET_DOTNET
    instance         TEXT NOT NULL,                  -- DRACARYS_INSTANCE_ID
    status           TEXT NOT NULL DEFAULT 'in_progress' CHECK (status IN ('in_progress', 'closed')),
    outcome          TEXT CHECK (outcome IS NULL OR outcome IN ('published', 'blocked', 'failed', 'no_candidate')),
    decision_kind    TEXT CHECK (decision_kind IS NULL OR decision_kind IN ('console', 'winforms')),
    justification    TEXT,
    evidence         JSON CHECK (evidence IS NULL OR json_valid(evidence)),
    started_at       TEXT NOT NULL,
    updated_at       TEXT NOT NULL,
    closed_at        TEXT,
    CHECK ((status = 'closed') = (outcome IS NOT NULL)),
    CHECK ((status = 'closed') = (closed_at IS NOT NULL)),
    CHECK (outcome IS NULL OR outcome = 'no_candidate' OR (automation_id IS NOT NULL AND source_commit IS NOT NULL)),
    CHECK (outcome <> 'blocked' OR justification IS NOT NULL)
);

CREATE UNIQUE INDEX IF NOT EXISTS cycle_date ON cycle (monorepo, local_date);
CREATE INDEX IF NOT EXISTS cycle_automation ON cycle (automation_id, source_commit, target_framework);

-- Dependencies assessed in the cycle: projects, packages, references, native
-- libraries, COM, Windows APIs, architecture and desktop. compatibility is
-- compatible, replaceable (with the replacement) or blocking (with the detail).
CREATE TABLE IF NOT EXISTS assessed_dependency (
    cycle_id      INTEGER NOT NULL,
    kind          TEXT NOT NULL,                     -- project, package, reference, native, com, windows_api, architecture, desktop
    name          TEXT NOT NULL,
    version       TEXT,
    compatibility TEXT NOT NULL CHECK (compatibility IN ('compatible', 'replaceable', 'blocking')),
    replacement   TEXT,
    detail        TEXT,
    assessed_at   TEXT NOT NULL,
    PRIMARY KEY (cycle_id, kind, name),
    CHECK (compatibility <> 'replaceable' OR replacement IS NOT NULL)
);

-- Attempts within the cycle (restarts and retries resume the same
-- automation and the same commit). The open attempt has no outcome.
CREATE TABLE IF NOT EXISTS cycle_attempt (
    cycle_id     INTEGER NOT NULL,
    number       INTEGER NOT NULL CHECK (number >= 1),
    instance     TEXT NOT NULL,
    stage        TEXT NOT NULL,                      -- selection, assessment, migration, validation, publication, notification
    started_at   TEXT NOT NULL,
    ended_at     TEXT,
    outcome      TEXT CHECK (outcome IS NULL OR outcome IN ('succeeded', 'failed', 'interrupted')),
    failure_code TEXT,
    message      TEXT,
    PRIMARY KEY (cycle_id, number),
    CHECK ((outcome IS NULL) = (ended_at IS NULL))
);

-- Validation of the candidate on each profile: source and candidate with the same
-- data. result approved, divergent (DIVERGENCE, with both sides) or
-- unavailable (VALIDATION_ENVIRONMENT_UNAVAILABLE, with the conditions to
-- resume).
CREATE TABLE IF NOT EXISTS migration_validation (
    id               INTEGER PRIMARY KEY,
    cycle_id         INTEGER NOT NULL,
    profile_id       TEXT NOT NULL,
    started_at       TEXT NOT NULL,
    ended_at         TEXT,
    result           TEXT CHECK (result IS NULL OR result IN ('approved', 'divergent', 'unavailable', 'failed')),
    code             TEXT,
    source_result    JSON CHECK (source_result IS NULL OR json_valid(source_result)),
    candidate_result JSON CHECK (candidate_result IS NULL OR json_valid(candidate_result)),
    details          JSON CHECK (details IS NULL OR json_valid(details)),
    CHECK ((result IS NULL) = (ended_at IS NULL))
);

CREATE INDEX IF NOT EXISTS migration_validation_cycle ON migration_validation (cycle_id, profile_id);

-- Publication of the validated migration: branch and tag migration/<automation>/<version>,
-- release with manifest and the monitor's confirmation (RegisterRelease). A
-- resumption reuses the same tag and the same release (MI-05).
CREATE TABLE IF NOT EXISTS publication (
    cycle_id         INTEGER PRIMARY KEY,
    automation_id    TEXT NOT NULL,
    version          TEXT NOT NULL,
    source_commit    TEXT NOT NULL,
    target_commit    TEXT NOT NULL,
    target_framework TEXT NOT NULL,
    branch           TEXT NOT NULL,
    tag              TEXT NOT NULL,
    manifest         JSON NOT NULL CHECK (json_type(manifest) IS 'object'),
    release_id       INTEGER,
    release_url      TEXT,
    notification_id  TEXT,
    confirmation     TEXT NOT NULL DEFAULT 'pending' CHECK (confirmation IN ('pending', 'consumed')),
    published_at     TEXT,
    confirmed_at     TEXT,
    CHECK ((confirmation = 'consumed') = (confirmed_at IS NOT NULL))
);

CREATE UNIQUE INDEX IF NOT EXISTS publication_tag ON publication (tag);
CREATE INDEX IF NOT EXISTS publication_automation ON publication (automation_id, source_commit, target_framework);

-- begin: delivery (the same DDL in drogon, gendry and samwell)
-- Pending deliveries of A2A notifications to the Three-Eyed Raven (Phase 07). The
-- same notification_id (UUID v7) goes in every resend, until a terminal
-- response. operation is the A2A skill; a2a_task, the task id on the server;
-- error, the reason for a refusal or for a 401. Dates ISO 8601 UTC with Z.
CREATE TABLE IF NOT EXISTS delivery (
    notification_id TEXT PRIMARY KEY,
    operation       TEXT NOT NULL CHECK (operation IN ('RegisterIssue', 'OpenPullRequest', 'RegisterRelease')),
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
