# Three-Eyed Raven

Keeps the local copy of the monorepo in sync and publishes the version available to Drogon in `refs/dracarys/available`, and receives the notifications of the other agents through one A2A server per sender. It is the only agent that opens pull requests (Phase 08). Variables: [`../VARIABLES.md`](../VARIABLES.md#three-eyed-raven).

## Entry points

| File | Run by | Command |
|---|---|---|
| `sync.mh` | the `raven-sync` service | `mhl run raven/sync.mh --env-file <empty file> --state-dir <the service's own>` |
| `validate.mh` | the `validate-raven` service, before `raven-sync` and the A2A servers | `mhl run raven/validate.mh --env-file <empty file>` |
| `a2a-drogon/` | the `raven-a2a-drogon` service, after `validate-raven`, with Drogon's token in `MHL_SERVE_TOKEN` (never `--token`) | `mhl serve a2a --addr :8710 raven/a2a-drogon` |

The sync loop is a `loop workflow` without `max` and without `--resume`; `DRACARYS_MAX_CYCLES` ends it in tests. The copy lives in `<DRACARYS_DATA_DIR>/monorepo`.

Each A2A server directory holds only the skills of its sender: every workflow declared there becomes a skill. `a2a-drogon/RegisterIssue.mh` is the only skill of `raven-a2a-drogon`; it records the notification and the link between the issue and the failed execution once per `notification_id` and answers `{status: "registered"}`, also to a resend. When the Raven's database is busy or locked, it answers `{status: "retry", reason}` instead of failing: the sender keeps the delivery pending and resends the same `notification_id` later. Every skill of the Raven follows this rule; a failed task stays a final refusal. The server needs `RAVEN_DB` and `DRACARYS_MONOREPO`; the A2A server does not deduplicate, so the idempotency lives in the skill.

## Other files at the root

| File | Content |
|---|---|
| `schema.sql` | The Raven's SQLite schema |

## lib/

| File | Content |
|---|---|
| `lib/sync-tools.mh` | The sync: state of the copy, the run with its attempts (`Sync`), the `sync_run` records (`SyncRuns`) and the support of the loop (`SyncLoop`) |
| `lib/notifications.mh` | The notifications received through the A2A servers (`RavenNotifications`): the check of the input, the single record of the notification and of the issue link |

## tests/

`mhl test raven/tests`, from `src/agents`. `sync.test.mh` runs the loop as a process and `notifications.test.mh` starts a real `mhl serve a2a` over `a2a-drogon/`; the others test `lib/`, `validate.mh` and the schema.
