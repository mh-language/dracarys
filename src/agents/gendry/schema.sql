-- Gendry's SQLite schema (F01-T07).
--
-- Applied by Gendry's loop (Phase 08) with Db.apply_schema
-- (execScript, one transaction). Everything is idempotent: CREATE ... IF NOT EXISTS.
--
-- Conventions (the same as the other agents):
-- - Dates in ISO 8601 UTC text with Z and second precision
--   (YYYY-MM-DDTHH:MM:SSZ), written by Db.now().
-- - JSON in columns of type JSON.
-- - No FOREIGN KEY; the relations live in the column names.
-- - commit_sha instead of commit, an SQLite reserved word.
-- - The reservation of the issue between instances does not live here: it is the ref
--   refs/dracarys/reservations/issue-<n> in the monorepo.

-- Fix issues read from GitHub, one row per issue. data is the parsed
-- "Failure data" block; problem, the reason of an issue that does not
-- proceed (AUTOMATION_ID_MISSING, AUTOMATION_UNKNOWN, FIELD_MISSING:<name>).
-- ignored: automation outside GENDRY_ENABLED_AUTOMATIONS (CO-04).
-- body_version is the git blob SHA-1 of the body read (F08-T04): with
-- insufficient_data, the comment of that version is already on the issue.
CREATE TABLE IF NOT EXISTS issue (
    number           INTEGER PRIMARY KEY CHECK (number >= 1),
    automation_id    TEXT,
    execution_id     TEXT,
    executed_version TEXT,
    failure_code     TEXT,
    data             JSON CHECK (data IS NULL OR json_type(data) IS 'object'),
    state            TEXT NOT NULL DEFAULT 'new' CHECK (state IN ('new', 'ignored', 'insufficient_data', 'in_progress', 'in_review', 'failed')),
    problem          TEXT,
    body_version     TEXT,
    read_at          TEXT NOT NULL,
    updated_at       TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS issue_state ON issue (state, updated_at);

-- Fix attempts of each issue (the initial one counts toward
-- GENDRY_MAX_ATTEMPTS). stage is the last recorded stage of the flow; the
-- open attempt has no outcome, and startup resumes those of its own
-- instance. closing is the last stage of an attempt whose end is decided
-- (details.closing: in_review, fix_failed or release); details carries what
-- each stage records for the next one (gendry/lib/fix.mh).
CREATE TABLE IF NOT EXISTS fix_attempt (
    issue_number INTEGER NOT NULL CHECK (issue_number >= 1),
    number       INTEGER NOT NULL CHECK (number >= 1),
    instance     TEXT NOT NULL,                      -- DRACARYS_INSTANCE_ID
    stage        TEXT NOT NULL,                      -- reservation, branch, ai, verification, candidate, validation, publication, handoff, closing
    branch       TEXT,                               -- fix/<n>-<automation>
    ai_provider  TEXT,
    started_at   TEXT NOT NULL,
    updated_at   TEXT NOT NULL,
    ended_at     TEXT,
    outcome      TEXT CHECK (outcome IS NULL OR outcome IN ('handed_off', 'failed', 'interrupted')),
    failure_code TEXT,
    message      TEXT,
    details      JSON CHECK (details IS NULL OR json_valid(details)),
    PRIMARY KEY (issue_number, number),
    CHECK ((outcome IS NULL) = (ended_at IS NULL))
);

CREATE INDEX IF NOT EXISTS fix_attempt_open ON fix_attempt (instance, ended_at);

-- Prepared candidates: the local commit of the fix and the tar exported to
-- DRACARYS_DATA_DIR/candidates/<id>.tar, which Drogon materializes in the validation.
CREATE TABLE IF NOT EXISTS candidate (
    id            TEXT PRIMARY KEY,                  -- candidate-<issue>-<NN>[-<instance>]
    issue_number  INTEGER NOT NULL CHECK (issue_number >= 1),
    attempt       INTEGER NOT NULL CHECK (attempt >= 1),
    automation_id TEXT NOT NULL,
    profile_id    TEXT NOT NULL,
    branch        TEXT NOT NULL,
    commit_sha    TEXT NOT NULL,
    file          TEXT NOT NULL,
    created_at    TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS candidate_attempt ON candidate (issue_number, attempt);

-- Validations requested from the API (POST /v1/internal/validations). The idempotency
-- key is written before the call, so that a restart repeats the
-- same key; execution_id is the returned id, and status follows the execution.
CREATE TABLE IF NOT EXISTS validation (
    idempotency_key TEXT PRIMARY KEY CHECK (length(idempotency_key) BETWEEN 1 AND 128),
    candidate_id    TEXT NOT NULL,
    execution_id    TEXT,
    status          TEXT NOT NULL DEFAULT 'requested' CHECK (status IN ('requested', 'pending', 'running', 'succeeded', 'failed')),
    result          JSON CHECK (result IS NULL OR json_type(result) IS 'object'),
    requested_at    TEXT NOT NULL,
    updated_at      TEXT NOT NULL,
    CHECK (status = 'requested' OR execution_id IS NOT NULL)
);

CREATE UNIQUE INDEX IF NOT EXISTS validation_execution ON validation (execution_id);
CREATE INDEX IF NOT EXISTS validation_candidate ON validation (candidate_id);

-- Pull request requests to the Raven (OpenPullRequest) and the response: opened,
-- with the number and the URL, or revalidate, when the branch changed (MO-08).
CREATE TABLE IF NOT EXISTS handoff (
    notification_id  TEXT PRIMARY KEY,               -- the same as the delivery's
    issue_number     INTEGER NOT NULL CHECK (issue_number >= 1),
    candidate_id     TEXT NOT NULL,
    source_branch    TEXT NOT NULL,
    target_branch    TEXT NOT NULL,
    validated_commit TEXT NOT NULL,
    status           TEXT NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'opened', 'revalidate')),
    pr_number        INTEGER CHECK (pr_number IS NULL OR pr_number >= 1),
    pr_url           TEXT,
    requested_at     TEXT NOT NULL,
    updated_at       TEXT NOT NULL,
    CHECK (status <> 'opened' OR (pr_number IS NOT NULL AND pr_url IS NOT NULL))
);

CREATE INDEX IF NOT EXISTS handoff_issue ON handoff (issue_number, status);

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
