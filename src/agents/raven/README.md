# Three-Eyed Raven

Keeps the local copy of the monorepo in sync and publishes the version available to Drogon in `refs/dracarys/available`, and receives the notifications of the other agents through one A2A server per sender. It is the only agent that opens pull requests (Phase 08). Variables: [`../VARIABLES.md`](../VARIABLES.md#three-eyed-raven).

## Entry points

| File | Run by | Command |
|---|---|---|
| `sync.mh` | the `raven-sync` service | `mhl run raven/sync.mh --env-file <empty file> --state-dir <the service's own>` |
| `validate.mh` | the `validate-raven` service, before `raven-sync` and the A2A servers | `mhl run raven/validate.mh --env-file <empty file>` |
| `a2a-drogon/` | the `raven-a2a-drogon` service, after `validate-raven`, with Drogon's token in `MHL_SERVE_TOKEN` (never `--token`) | `mhl serve a2a --addr :8710 raven/a2a-drogon` |
| `a2a-gendry/` | the `raven-a2a-gendry` service, after `validate-raven`, with Gendry's token in `MHL_SERVE_TOKEN` (the value of Gendry's `GENDRY_RAVEN_TOKEN`, never `--token`) | `mhl serve a2a --addr :8711 raven/a2a-gendry` |

The sync loop is a `loop workflow` without `max` and without `--resume`; `DRACARYS_MAX_CYCLES` ends it in tests. The copy lives in `<DRACARYS_DATA_DIR>/monorepo`.

Each A2A server directory holds only the skills of its sender: every workflow declared there becomes a skill. `a2a-drogon/RegisterIssue.mh` is the only skill of `raven-a2a-drogon`; it records the notification and the link between the issue and the failed execution once per `notification_id` and answers `{status: "registered"}`, also to a resend. When the Raven's database is busy or locked, it answers `{status: "retry", reason}` instead of failing: the sender keeps the delivery pending and resends the same `notification_id` later. Every skill of the Raven follows this rule; a failed task stays a final refusal. The server needs `RAVEN_DB` and `DRACARYS_MONOREPO`; the A2A server does not deduplicate, so the idempotency lives in the skill.

The `pull_request` table keeps one row per pull request: a fix pull request of Gendry has the issue (`issue_number`) and no automation; a migration pull request of Samwell, opened from `migration/<automation>/<commit>`, has the automation (`automation_id`) and no issue. The notification table accepts `OpenPullRequest` from `gendry` and from `samwell`.

`a2a-gendry/OpenPullRequest.mh` is the only skill of `raven-a2a-gendry`, so a call that arrives there comes from Gendry. It checks the input (the monorepo, the UUID, the issue, the branch `fix/<issue_number>-<automation>`, the full SHA, the description and from 1 to 50 checks) before the database, records the notification once per `notification_id` and then makes the GitHub calls with `RAVEN_GITHUB_TOKEN`, the only token allowed to create pull requests:

1. `GET git/ref/heads/<source_branch>`: another commit, or no branch, answers `{status: "revalidate"}` and opens nothing (MO-08);
2. `GET pulls?state=open&head=<owner>:<source_branch>&base=<target_branch>`: the open pull request found is the answer (MO-07);
3. otherwise `POST pulls`, titled `Fix #<issue>: <first line of the description>`, with a body that links the issue (`Fixes #<issue>.`) and lists the description, the checks and the candidate; a 422 "A pull request already exists" leads to the same search again.

The answer `{status: "opened", number, url}` (or `revalidate`) is recorded in the notification, and the pull request in `pull_request`, with its issue; a resend with the same `notification_id` gets the recorded answer without calling GitHub, and the same id with other data is refused. A failure on the Raven's side answers `{status: "retry", reason}`: the database busy or locked, and GitHub unreachable, 401, 403, 408, 429 or 5xx. Any other GitHub failure fails the task. The server needs `RAVEN_DB`, `DRACARYS_MONOREPO`, `GITHUB_API_URL` and `RAVEN_GITHUB_TOKEN`; each GitHub call has the default timeout of 60s.

## Other files at the root

| File | Content |
|---|---|
| `schema.sql` | The Raven's SQLite schema |

## lib/

| File | Content |
|---|---|
| `lib/sync-tools.mh` | The sync: state of the copy, the run with its attempts (`Sync`), the `sync_run` records (`SyncRuns`) and the support of the loop (`SyncLoop`) |
| `lib/notifications.mh` | The notifications received through the A2A servers (`RavenNotifications`): the check of the input, the single record of the notification and of the issue link |
| `lib/pull-requests.mh` | The opening or recovery of a pull request (`RavenPullRequests`): the check of Gendry's input, the title and the body, the GitHub calls as a state machine with pure decisions, and the record of the answer and of the pull request. The core (`answer`) takes a request of any sender: a fix request carries the issue, and a migration request of Samwell the automation (its skill, on `raven-a2a-samwell`, comes in F09-T09) |

## tests/

`mhl test raven/tests`, from `src/agents`. `sync.test.mh` runs the loop as a process, `notifications.test.mh` starts a real `mhl serve a2a` over `a2a-drogon/` and `pull-requests.test.mh` one over `a2a-gendry/`; the others test `lib/`, `validate.mh` and the schema. The round trip of `OpenPullRequest` with the FakeGitHub is in the E2E of Phase 08.
