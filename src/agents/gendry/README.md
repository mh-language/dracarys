# Gendry

Prepares fixes of failed automations with AI, for human review (Phase 08). Variables: [`../VARIABLES.md`](../VARIABLES.md#gendry).

## Entry points

| File | Run by | Command |
|---|---|---|
| `gendry.mh` | the `gendry-a` and `gendry-b` services (`init: true`) | `mhl run gendry/gendry.mh --env-file <empty file> --state-dir <the service's own>`, no `--input`, never `--resume` |
| `worker.mh` | `gendry.mh`, in the background, one process per fix issue | `mhl run gendry/worker.mh --env-file /dev/null --state-dir <data>/gendry/workers/<n>/state --input issue=<n> --input mode=<process\|resume>` |
| `validate.mh` | the `validate-gendry` service, before the agent | `mhl run gendry/validate.mh --env-file <empty file>` |

`gendry.mh` is a loop workflow without max (`lib/loop.mh`): it validates the configuration and applies the schema at startup, then, each iteration, reaps the workers that ended, renews the reservations of the instance's open attempts every `GENDRY_RESERVATION_TTL`/3, processes the due deliveries against `raven-a2a-gendry` (not those of an issue whose reservation the renewal found lost: the worker that resumes that attempt abandons it and cancels its pending request; and a pending request goes out only after the loop renews the issue's reservation), and starts workers up to `GENDRY_MAX_CONCURRENT`: first the instance's open attempts (all of them at startup), then the open issues with `dracarys:fix` (without `dracarys:in-review` or `dracarys:fix-failed`), unless a credential failure stopped the intake until the next restart. It never runs a fix itself. Its log goes to stdout and stderr, as Drogon's loop does: one line per worker started, not started or ended, per stop of the intake and per failed phase, each with the issue number (`lib/loop.mh` lists them). The observability of Phase 12 (events and status) is a proposal, not implemented.

`worker.mh` makes one pass of the fix flow over one issue (`lib/workers.mh`) and ends: `process` claims the issue with the catalog that the loop wrote in `gendry/workers/<n>/catalog.json`, `resume` takes up the instance's open attempt. It receives only `GENDRY_GITHUB_TOKEN`, `GENDRY_RAVEN_TOKEN` and the AI provider's key (`Shell` with `env_keep`), writes the end of its pass to `gendry/workers/<n>/result.json` (outcome, attempt, code and stop, without the message) and its output, the log lines of the fix flow (`lib/fix-log.mh`), to `gendry/logs/<n>.log`. `DRACARYS_MAX_CYCLES` (tests only) ends the loop after that many iterations.

`validate.mh` also checks the AI variables together (`AiConfig.problems` of `common/ai.mh`): the provider of the mode, the chosen provider's key, the model in API mode and the test command. `GendryConfig.require_valid()` is the startup check the agent's loop reuses.

## Other files at the root

| File | Content |
|---|---|
| `schema.sql` | Gendry's SQLite schema |
| `worker.input.json` | The inputs of `worker.mh`; `lib/workers.mh` declares it as a schema to find `worker.mh` beside it |

## lib/

| File | Content |
|---|---|
| `lib/issue.mh` | The reading of the fix issue (`FixIssue`), pure: the Failure data block of `common/issues.mh`, the required fields and the first problem (`AUTOMATION_ID_MISSING`, `AUTOMATION_UNKNOWN`, `FIELD_MISSING:<name>`, in this order), the automation ids of the monorepo index and the enablement by `GENDRY_ENABLED_AUTOMATIONS` |
| `lib/fix.mh` | The fix flow (F08-T04) and the AI failure policy (F08-T05): `FixConfig.read`, `FixCatalog.refresh` and the loop's API in `Fix` (`process`, `resume`, `apply_answer`, `look`, `open_issues`, `answered_issues`, `renew_open`); the stages of an attempt (reservation, branch, ai, verification, candidate, validation, publication, handoff, closing), each recorded in `fix_attempt`, through `Fix.record_stage`, and each end of a pass through `Fix.record_outcome`, where the log lines of the flow are written (`lib/fix-log.mh`) |
| `lib/fix-rules.mh` | The pure rules of the flow (`FixRules`): the entry in the order of issue #45, the names (branch, reservation ref, candidate id, validation key), the comment markers and texts, the classification of failures and the action of the failure policy, the stage a resumption starts from, the Raven's answer and the pull request request |
| `lib/fix-records.mh` | What the flow writes to Gendry's SQLite (`FixRecords`): the issue, the attempts and their stages, the candidate, the validations and the handoffs; a stage write applies only to an open attempt |
| `lib/fix-log.mh` | The log lines of the fix flow (`FixLog`, F08-T06): one pure builder per fact, called by `Fix.record_stage`, `Fix.record_outcome`, the failure policy and the stages, each line starting with `issue #<n>` (and `attempt <k>` inside an attempt), messages through `Shell.summary`; the outcomes that the loop repeats go once per process |
| `lib/loop.mh` | The loop's body (`GendryLoop`, F08-T06): the four phases of an iteration (reap, renew, deliver, dispatch), the holds after each outcome, the stop of the intake, the cadence of the renewal and of the listing, and the loop's log lines |
| `lib/workers.mh` | The worker processes (`GendryWorkers`): their folder, their start through `Shell` with only their own credentials, their liveness by pid and command line, their result and their cleanup; and what `worker.mh` runs (`WorkerProcess`) |
| `lib/fix-work.mh` | The effects of an attempt: the paths under `DRACARYS_DATA_DIR/gendry` (`FixPaths`), the working copy and the control repositories, the body version and the exclusive candidate file (`FixCopy`), the build (`FixBuild`) and the API client (`FixApi`) |

## tests/

`mhl test gendry/tests`, from `src/agents`: `validate.mh`, the schema and the reading of the fix issue (`issue.test.mh`, with issues #42 to #45 of `doc/fixtures-de-teste.md` and the index of the test monorepo), and the fix flow:

- `fix-rules.test.mh`, `fix-records.test.mh` and `fix-work.test.mh`: the rules, the records and the effects, with local repositories and a fake `dotnet`;
- `fix.test.mh`: the stages and the failure policy in the process, against a local bare origin, with no credential (GitHub and the Raven point where nothing answers);
- `fix-process.test.mh`: runs of `tests/fixtures/gendry-fix.mh` against the FakeGitHub, the API and `raven/a2a-gendry`, each started from the local build (`incomplete` when a build or `dotnet` is missing), from the issue to the pull request in review, the entry decisions and the failure policy;
- `fix-log.test.mh`: the log line of each fact and its level, the once-per-process rule and the notes of the stages;
- `worker.test.mh`: the workers' paths and start line, the credentials they keep, their liveness, their end and cleanup, and runs of `worker.mh`;
- `gendry.test.mh`: the loop's pure rules (holds, resumptions, listing, cadences, log lines) and process runs of `gendry.mh` in the background over the same world: an issue taken to review through a worker, with the loop's and the worker's log lines; a credential failure that stops the intake until a restart; the renewal while a worker waits for the validation, and the resumption of the attempt by a restarted loop.

`tests/fixtures/gendry-fix.mh` is a test fixture only.
