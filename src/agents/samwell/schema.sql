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
-- the cycle: proposed (the migration pull request is open), blocked (with
-- block_code, justification and evidence), failed or no_candidate. block_code
-- is the code of the block (F09-T04): DEPENDENCY_BLOCKED (assessment),
-- CONSOLE_CONVERSION_BLOCKED (port), BUILD_FAILED, TESTS_FAILED or
-- WINDOWS_ONLY_API (verification); a blocked cycle always has one, and only a
-- blocked cycle. decision_kind records console or winforms (a Windows Forms
-- automation converted to Console).
CREATE TABLE IF NOT EXISTS cycle (
    id               INTEGER PRIMARY KEY,
    monorepo         TEXT NOT NULL,                  -- owner/repo
    local_date       TEXT NOT NULL CHECK (local_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    automation_id    TEXT,
    source_commit    TEXT,
    target_framework TEXT NOT NULL,                  -- SAMWELL_TARGET_DOTNET
    instance         TEXT NOT NULL,                  -- DRACARYS_INSTANCE_ID
    status           TEXT NOT NULL DEFAULT 'in_progress' CHECK (status IN ('in_progress', 'closed')),
    outcome          TEXT CHECK (outcome IS NULL OR outcome IN ('proposed', 'blocked', 'failed', 'no_candidate')),
    block_code       TEXT CHECK (block_code IS NULL OR block_code IN ('DEPENDENCY_BLOCKED', 'CONSOLE_CONVERSION_BLOCKED', 'BUILD_FAILED', 'TESTS_FAILED', 'WINDOWS_ONLY_API')),
    decision_kind    TEXT CHECK (decision_kind IS NULL OR decision_kind IN ('console', 'winforms')),
    justification    TEXT,
    evidence         JSON CHECK (evidence IS NULL OR json_valid(evidence)),
    started_at       TEXT NOT NULL,
    updated_at       TEXT NOT NULL,
    closed_at        TEXT,
    CHECK ((status = 'closed') = (outcome IS NOT NULL)),
    CHECK ((status = 'closed') = (closed_at IS NOT NULL)),
    CHECK (outcome IS NULL OR outcome = 'no_candidate' OR (automation_id IS NOT NULL AND source_commit IS NOT NULL)),
    CHECK (outcome <> 'blocked' OR justification IS NOT NULL),
    CHECK ((outcome IS 'blocked') = (block_code IS NOT NULL))
);

CREATE UNIQUE INDEX IF NOT EXISTS cycle_date ON cycle (monorepo, local_date);
CREATE INDEX IF NOT EXISTS cycle_automation ON cycle (automation_id, source_commit, target_framework);

-- Dependencies assessed in the cycle (F09-T04, samwell/lib/assessment.mh):
-- projects, packages, references, native libraries, COM, Windows APIs,
-- Windows-style paths, architecture and desktop. project is the project of the
-- solution that uses the dependency (a path in the monorepo, with /); for a
-- project row, the project that references it, or the project itself when it
-- comes from the solution (the manifest, the automation folder or a .sln).
-- compatibility is compatible, replaceable (with the replacement) or blocking
-- (with the detail); classified_by is catalog (the deterministic rules and
-- catalog) or ai (a case outside the catalog). A new assessment of the cycle
-- replaces its rows.
CREATE TABLE IF NOT EXISTS assessed_dependency (
    cycle_id      INTEGER NOT NULL,
    project       TEXT NOT NULL,
    kind          TEXT NOT NULL,                     -- project, package, reference, native, com, windows_api, path, architecture, desktop
    name          TEXT NOT NULL,
    version       TEXT,
    compatibility TEXT NOT NULL CHECK (compatibility IN ('compatible', 'replaceable', 'blocking')),
    replacement   TEXT,
    detail        TEXT,
    classified_by TEXT NOT NULL CHECK (classified_by IN ('catalog', 'ai')),
    assessed_at   TEXT NOT NULL,
    PRIMARY KEY (cycle_id, project, kind, name),
    CHECK (compatibility <> 'replaceable' OR replacement IS NOT NULL),
    CHECK (compatibility <> 'blocking' OR detail IS NOT NULL)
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

-- The port of the cycle that passed the checks of the port (F09-T05,
-- samwell/lib/migration.mh): the attempt; base_commit, the tip of
-- SAMWELL_BASE_BRANCH where it started; candidate_commit, the local commit of
-- the candidate on the branch migration/<automation>/<12>, child of
-- base_commit, which the verification checks; summary, the AI's summary;
-- files, the paths changed; changes, the changes that the AI listed; and
-- interactions, the interactions of Windows Forms replaced by an argument,
-- the configuration, the output or the exit code
-- ([{interaction, replacement, detail}], empty for a console automation).
-- One row per cycle: a port redone replaces it.
CREATE TABLE IF NOT EXISTS migration_port (
    cycle_id         INTEGER PRIMARY KEY,
    attempt          INTEGER NOT NULL CHECK (attempt >= 1),
    base_commit      TEXT NOT NULL CHECK (length(base_commit) = 40),
    candidate_commit TEXT NOT NULL CHECK (length(candidate_commit) = 40),
    summary          TEXT NOT NULL,
    files            JSON NOT NULL CHECK (json_type(files) IS 'array'),
    changes          JSON NOT NULL CHECK (json_type(changes) IS 'array'),
    interactions     JSON NOT NULL CHECK (json_type(interactions) IS 'array'),
    ported_at        TEXT NOT NULL
);

-- Checks of a candidate on the Linux target profile (profile_id, the
-- SAMWELL_TARGET_PROFILE of the check), without running the source (the
-- behavior is validated by a person, in the pull request). One row per check
-- of a candidate commit (commit_sha); a check redone on another commit (a
-- resumed publication whose branch moved, MI-05, or revalidate) gets new
-- rows. kind:
-- - build: the build with the image's SDK, CA1416 as an error;
-- - tests: the test projects of the solution (skipped when there is none);
-- - ca1416: the platform compatibility analyzer finds no Windows-only API.
-- result passed, failed or skipped; only a failed check has a code, and it
-- has one: BUILD_FAILED, TESTS_FAILED or WINDOWS_ONLY_API, which blocks the
-- migration. output is the relevant excerpt of the output; details, what the
-- code needs, such as the API and the place of use of WINDOWS_ONLY_API (MI-06).
CREATE TABLE IF NOT EXISTS migration_validation (
    id          INTEGER PRIMARY KEY,
    cycle_id    INTEGER NOT NULL,
    profile_id  TEXT NOT NULL,                       -- SAMWELL_TARGET_PROFILE
    commit_sha  TEXT NOT NULL,                       -- the candidate commit checked
    kind        TEXT NOT NULL CHECK (kind IN ('build', 'tests', 'ca1416')),
    started_at  TEXT NOT NULL,
    ended_at    TEXT,
    result      TEXT CHECK (result IS NULL OR result IN ('passed', 'failed', 'skipped')),
    code        TEXT CHECK (code IS NULL OR code IN ('BUILD_FAILED', 'TESTS_FAILED', 'WINDOWS_ONLY_API')),
    output      TEXT,
    details     JSON CHECK (details IS NULL OR json_valid(details)),
    CHECK ((result IS NULL) = (ended_at IS NULL)),
    CHECK ((result IS 'failed') = (code IS NOT NULL))
);

CREATE INDEX IF NOT EXISTS migration_validation_cycle ON migration_validation (cycle_id, commit_sha, kind);

-- Publication of a verified migration (MI-02, MI-05): a branch and the pull
-- request that the Raven opens from it.
-- - branch: migration/<automation>/<commit>, where <commit> is the first 12
--   characters of the source commit (publication_branch checks it), created
--   from the tip of target_branch (SAMWELL_BASE_BRANCH, the target of the
--   pull request); a resumed publication reuses the same branch;
-- - verified_commit: the commit of the branch that passed the checks
--   (migration_validation), which goes as validated_commit in OpenPullRequest;
--   when the branch points to another commit, or the Raven answers
--   revalidate, the checks are redone on its tip and verified_commit moves;
-- - published_at: the push of the branch, or the check of the existing one;
-- - notification_id and requested_at: the OpenPullRequest delivery to the
--   Raven (its status lives in delivery), recorded after the push; a new
--   delivery replaces them;
-- - pr_number, pr_url and opened_at: the pull request of the Raven's answer
--   opened.
CREATE TABLE IF NOT EXISTS publication (
    cycle_id         INTEGER PRIMARY KEY,
    automation_id    TEXT NOT NULL,
    source_commit    TEXT NOT NULL,
    target_framework TEXT NOT NULL,
    branch           TEXT NOT NULL,
    target_branch    TEXT NOT NULL,                  -- SAMWELL_BASE_BRANCH
    verified_commit  TEXT NOT NULL,
    notification_id  TEXT,
    pr_number        INTEGER CHECK (pr_number IS NULL OR pr_number >= 1),
    pr_url           TEXT,
    created_at       TEXT NOT NULL,
    published_at     TEXT,
    requested_at     TEXT,
    opened_at        TEXT,
    updated_at       TEXT NOT NULL,
    CONSTRAINT publication_branch CHECK (length(source_commit) >= 12 AND branch = 'migration/' || automation_id || '/' || substr(source_commit, 1, 12)),
    CHECK ((notification_id IS NULL) = (requested_at IS NULL)),
    CHECK (notification_id IS NULL OR published_at IS NOT NULL),
    CHECK ((pr_number IS NULL) = (pr_url IS NULL)),
    CHECK ((pr_number IS NULL) = (opened_at IS NULL)),
    CHECK (pr_number IS NULL OR notification_id IS NOT NULL)
);

CREATE INDEX IF NOT EXISTS publication_automation ON publication (automation_id, source_commit, target_framework);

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
