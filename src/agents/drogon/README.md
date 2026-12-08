# Drogon

Runs the automations of the monorepo: it reserves the pending commands, runs each one in its own process, classifies the failures, opens the fix issue of the fixable ones and notifies the Three-Eyed Raven (`RegisterIssue`). Only the main loop, which holds the credentials, talks to GitHub and to the Raven; the execution process never does. Variables: [`../VARIABLES.md`](../VARIABLES.md#drogon).

## Entry points

| File | Run by | Command |
|---|---|---|
| `drogon.mh` | the `drogon` service, with `init: true` so that the finished execution processes are reaped | `mhl run drogon/drogon.mh --env-file <empty file> --state-dir <the service's own>` |
| `worker.mh` | `drogon.mh`, in the background (`nohup`), one process per reserved command, without credentials | `mhl run <absolute path>/drogon/worker.mh --env-file /dev/null --state-dir <DRACARYS_DATA_DIR>/state/worker/<command> --input command=<id> --input reserved_until=<deadline>` |
| `validate.mh` | the `validate-drogon` service, before `drogon` | `mhl run drogon/validate.mh --env-file <empty file>` |

The loop is a `loop workflow` without `max` and without `--resume`; `DRACARYS_MAX_CYCLES` ends it in tests. The execution process writes the outcome only while the reservation is still its own; its output goes to `<DRACARYS_DATA_DIR>/logs/worker/<command>.log`.

## Other files at the root

| File | Content |
|---|---|
| `schema.sql` | Drogon's SQLite schema, also the single source of the API's tables |
| `worker.input.json` | The inputs of `worker.mh`; `drogon.mh` declares it as a schema to find `worker.mh` beside it |

## lib/

| File | Content |
|---|---|
| `lib/execution.mh` | The command table and the execution of one command: reservation, recovery of orphans, profile compatibility, build, attempts with timeout and the writes that check the reservation (`Commands`, `Compatibility`, `Builds`, `Attempts`, `Execution`, `WorkerSettings`) |
| `lib/versions.mh` | The version a command runs: pinned once and materialized in `work/<command>/` with `git archive` and `bsdtar` (`Versions`) |
| `lib/triage.mh` | The classification of a failed command: `transient`, `fixable` or `no_action` (`Triage`) |
| `lib/issues.mh` | The fix issue of a fixable command: the model of issue #42 (`IssueTemplate`, whose Failure data block is `FailureData` of `common/issues.mh`), the opening without duplicates and the `RegisterIssue` delivery (`DrogonIssues`) |

## tests/

`mhl test drogon/tests`, from `src/agents`. `drogon.test.mh` and `worker.test.mh` run the loop and the execution process as real processes; `notifications.test.mh` runs the loop against a real `raven-a2a-drogon` server (`mhl serve a2a`); the others test `lib/`, `validate.mh` and the schema.
