# Three-Eyed Raven

Keeps the local copy of the monorepo in sync with the monitored branch and publishes the version available in `refs/dracarys/available`. Variables: [`../VARIABLES.md`](../VARIABLES.md#three-eyed-raven).

## Entry points

| File | Run by | Command |
|---|---|---|
| `sync.mh` | the sync loop | `mhl run raven/sync.mh --env-file <empty file> --state-dir <its own>` |
| `validate.mh` | the startup validation, before `sync.mh` | `mhl run raven/validate.mh --env-file <empty file>` |

The sync loop is a `loop workflow` without `max` and without `--resume`; `DRACARYS_MAX_CYCLES` ends it in tests. The copy lives in `<DRACARYS_DATA_DIR>/monorepo`.

## Other files at the root

| File | Content |
|---|---|
| `schema.sql` | The Raven's SQLite schema |

## lib/

| File | Content |
|---|---|
| `lib/types.mh` | The types of a sync run, shared by the files below: its configuration (`SyncConfig`), one attempt (`SyncAttempt`) and its outcome (`SyncOutcome`) |
| `lib/raven-config.mh` | The declaration of the Raven's variables (`RavenConfig`), the common ones and its own, which `validate.mh` and the loop check at startup |
| `lib/sync.mh` | One sync run (`Sync`): the attempts, the retry of the operation that failed, the outcome and its log line |
| `lib/sync-operations.mh` | The git operations of an attempt on the local copy (`SyncOperations`): clone, or fetch and pull, and the publication of `refs/dracarys/available` |
| `lib/sync-runs.mh` | The `sync_run` records (`SyncRuns`): the start, each attempt, the conclusion and the recovery of the runs left in progress |
| `lib/sync-loop.mh` | The work of the loop outside its control flow (`SyncLoop`): the startup, with the validation and the schema (`RavenSchemaSql`), one sync per iteration and the wait between runs |

## tests/

`mhl test raven/tests`, from `src/agents`. Each tool of `lib/` has its test, named after its file: `sync.test.mh` tests the `Sync` tool of `lib/sync.mh`, and so on. `raven-sync.test.mh` runs the loop, `sync.mh`, as a process, and `schema.test.mh` tests `schema.sql`. `validate.mh` runs as a process in `../tests/startup.test.mh`. The sync scenarios against the FakeGitHub are in `src/tests/e2e/sync.test.mh`.
