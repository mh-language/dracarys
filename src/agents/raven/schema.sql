-- SQLite schema of the Three-Eyed Raven (F01-T07).
--
-- Applied by the sync loop with Db.apply_schema (execScript, one
-- transaction). Everything is idempotent: CREATE ... IF NOT EXISTS.
--
-- Conventions:
-- - Dates in ISO 8601 UTC text with Z and second precision
--   (YYYY-MM-DDTHH:MM:SSZ), written by Db.now().
-- - JSON in columns of type JSON.
-- - No FOREIGN KEY; the relations live in the column names.
-- - commit_sha instead of commit, an SQLite reserved word.

-- Sync runs of the monitored branch (F04-T03). One row per run:
-- the start, the attempts, the available commit on success or the operation and the
-- error on failure. On the first sync that fails, error records that the
-- monorepo is unavailable for execution.
-- Written by raven/lib/sync-runs.mh (SyncRuns): attempts is updated as each attempt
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
