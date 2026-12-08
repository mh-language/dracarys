-- SQLite schema of the Three-Eyed Raven (F01-T07).
--
-- Applied by the sync loop (Phase 04) and by the A2A servers (Phases
-- 07 to 09) with Db.apply_schema (execScript, one transaction). Everything is
-- idempotent: CREATE ... IF NOT EXISTS.
--
-- Conventions (the same as the other agents):
-- - Dates in ISO 8601 UTC text with Z and second precision
--   (YYYY-MM-DDTHH:MM:SSZ), written by Db.now().
-- - JSON in columns of type JSON.
-- - No FOREIGN KEY; the relations live in the column names.
-- - commit_sha instead of commit, an SQLite reserved word.

-- Sync runs of the monitored branch (F04-T03). One row per run:
-- the start, the attempts, the available commit on success or the operation and the
-- error on failure. On the first sync that fails, error records that the
-- monorepo is unavailable for execution.
-- Written by raven/sync-tools.mh (SyncRuns): attempts is updated as each attempt
-- starts, and failed_operation and error as each attempt fails, so a run that
-- succeeded after a retry keeps the failure of the earlier attempt.
-- failed_operation is clone, fetch or pull, or unknown when the copy could not be
-- inspected or the process ended during the run.
CREATE TABLE IF NOT EXISTS sync_run (
    id               INTEGER PRIMARY KEY,
    started_at       TEXT NOT NULL,
    ended_at         TEXT,
    status           TEXT NOT NULL DEFAULT 'in_progress' CHECK (status IN ('in_progress', 'succeeded', 'failed')),
    branch           TEXT NOT NULL,
    commit_sha       TEXT,
    failed_operation TEXT,                           -- clone, fetch, pull or unknown
    error            TEXT,
    attempts         INTEGER NOT NULL DEFAULT 0 CHECK (attempts >= 0),
    CHECK ((status = 'in_progress') = (ended_at IS NULL)),
    CHECK (status <> 'succeeded' OR commit_sha IS NOT NULL),
    CHECK (status <> 'failed' OR (failed_operation IS NOT NULL AND error IS NOT NULL))
);

-- Last successful run (the available version) and last run of each status.
CREATE INDEX IF NOT EXISTS sync_run_status ON sync_run (status, started_at);

-- Notifications received by the three A2A servers. The server the call
-- arrives at identifies the sender, and each one publishes only its own skill:
-- RegisterIssue from Drogon, OpenPullRequest from Gendry (fix pull requests)
-- and from Samwell (migration pull requests). status is the last response
-- returned (received while the skill has not answered), and a repeated
-- delivery gets the same response.
CREATE TABLE IF NOT EXISTS notification (
    notification_id TEXT PRIMARY KEY,
    sender          TEXT NOT NULL,
    operation       TEXT NOT NULL,
    payload         JSON NOT NULL CHECK (json_type(payload) IS 'object'),
    status          TEXT NOT NULL DEFAULT 'received',
    response        JSON CHECK (response IS NULL OR json_valid(response)),
    received_at     TEXT NOT NULL,
    updated_at      TEXT NOT NULL,
    CONSTRAINT notification_sender CHECK (
        (sender = 'drogon' AND operation = 'RegisterIssue')
        OR (sender = 'gendry' AND operation = 'OpenPullRequest')
        OR (sender = 'samwell' AND operation = 'OpenPullRequest')
    ),
    CONSTRAINT notification_status CHECK (status IN ('received', 'registered', 'opened', 'revalidate'))
);

CREATE INDEX IF NOT EXISTS notification_operation ON notification (operation, status);

-- Link between the issue opened by Drogon and the failed execution (RegisterIssue).
CREATE TABLE IF NOT EXISTS issue_execution_link (
    monorepo        TEXT NOT NULL,                   -- owner/repo
    issue_number    INTEGER NOT NULL CHECK (issue_number >= 1),
    execution_id    TEXT NOT NULL,
    notification_id TEXT NOT NULL,
    registered_at   TEXT NOT NULL,
    PRIMARY KEY (monorepo, issue_number, execution_id)
);

CREATE INDEX IF NOT EXISTS issue_execution_link_execution ON issue_execution_link (execution_id);

-- Pull requests opened or recovered by the Raven (OpenPullRequest): the fix
-- pull requests of Gendry's candidates, with the issue (issue_number) and
-- without automation_id, and the migration pull requests of Samwell, from the
-- branch migration/<automation>/<commit>, with the automation (automation_id)
-- and without an issue; pull_request_subject requires exactly one of the two.
-- A single PR per candidate: the same source branch and the same validated
-- commit. Written by raven/lib/pull-requests.mh with INSERT OR REPLACE, one
-- row per pull request with the last candidate the Raven confirmed for it: a
-- pull request recovered for a new commit of its branch (after revalidate)
-- moves its row to that commit.
CREATE TABLE IF NOT EXISTS pull_request (
    monorepo         TEXT NOT NULL,
    number           INTEGER NOT NULL CHECK (number >= 1),
    url              TEXT NOT NULL,
    issue_number     INTEGER CHECK (issue_number IS NULL OR issue_number >= 1),    -- fix (Gendry)
    automation_id    TEXT CHECK (automation_id IS NULL OR automation_id <> ''),    -- migration (Samwell)
    source_branch    TEXT NOT NULL,
    target_branch    TEXT NOT NULL,
    validated_commit TEXT NOT NULL,
    notification_id  TEXT NOT NULL,
    registered_at    TEXT NOT NULL,
    PRIMARY KEY (monorepo, number),
    CONSTRAINT pull_request_subject CHECK ((issue_number IS NULL) <> (automation_id IS NULL))
);

CREATE UNIQUE INDEX IF NOT EXISTS pull_request_candidate ON pull_request (monorepo, source_branch, validated_commit);
CREATE INDEX IF NOT EXISTS pull_request_issue ON pull_request (issue_number);
CREATE INDEX IF NOT EXISTS pull_request_automation ON pull_request (automation_id);
