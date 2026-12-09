# Dracarys agents (MHL)

MHL project of the four agents (Drogon, Three-Eyed Raven, Gendry and Samwell Tarly), of the common tools and of operations. The runtime is **MHL 3.5.1** (`mhl version`), recorded in `mhlproj.json`.

## Layout

Every agent folder has the same shape, so its entry points are the files at its root:

```
<agent>/
  README.md     who runs each entry point, and how
  *.mh          entry points: the files that mhl run starts (services, processes, validation)
  schema.sql    the agent's SQLite schema
  lib/          the tools that the entry points import
  tests/        the agent's mhl test files
```

`common/` holds the tools shared by every agent, with its tests in `common/tests/`. The top-level `tests/` holds the test support, the process fixtures and the tests that cross agents. A new entry point goes at the agent's root, a new tool in `lib/` and its test in `tests/`.

### Entry points

| Agent | Entry point | Run by |
|---|---|---|
| [Drogon](drogon/README.md) | `drogon/drogon.mh` | the `drogon` service: the continuous loop (`loop workflow Drogon`) |
| | `drogon/worker.mh` | `drogon.mh`, in the background, one process per reserved command (`workflow DrogonWorker`) |
| | `drogon/validate.mh` | the `validate-drogon` service, before `drogon` (`workflow ValidateDrogon`) |
| [Three-Eyed Raven](raven/README.md) | `raven/sync.mh` | the `raven-sync` service: the sync loop (`loop workflow RavenSync`) |
| | `raven/validate.mh` | the `validate-raven` service, before `raven-sync` and the A2A servers (`workflow ValidateRaven`) |
| | `raven/a2a-drogon/` | the `raven-a2a-drogon` service: `mhl serve a2a` over the directory, whose only skill is `RegisterIssue` (`raven/a2a-drogon/RegisterIssue.mh`) |
| | `raven/a2a-gendry/` | the `raven-a2a-gendry` service: `mhl serve a2a` over the directory, whose only skill is `OpenPullRequest` (`raven/a2a-gendry/OpenPullRequest.mh`) |
| [Gendry](gendry/README.md) | `gendry/gendry.mh` | the `gendry-a` and `gendry-b` services: the fix loop (`loop workflow Gendry`) |
| | `gendry/worker.mh` | `gendry.mh`, in the background, one process per fix issue, at most `GENDRY_MAX_CONCURRENT` (`workflow GendryWorker`) |
| | `gendry/validate.mh` | the `validate-gendry` service, before the instances (`workflow ValidateGendry`) |
| [Samwell Tarly](samwell/README.md) | `samwell/samwell.mh` | the `samwell` service: the daily migration cycle (`loop workflow Samwell`); with `SAMWELL_ENABLED=true`, only on Linux |
| | `samwell/validate.mh` | the `validate-samwell` service, before `samwell` (`workflow ValidateSamwell`); with `SAMWELL_ENABLED=true`, only on Linux |

Every `mhl run` service starts with `--env-file` pointing to an empty file and its own `--state-dir`; an A2A server is `mhl serve a2a <dir>`, with its token in `MHL_SERVE_TOKEN`. The commands are in each agent's README.

### Common tools

| Path | Content |
|---|---|
| `common/config.mh` | Typed declaration of the environment variables, pure rule `problems(declaration, raw)` and `require_valid(declaration)` |
| `common/variables.mh` | Variables common to the four agents, domain formats (absolute path, identifier, `owner/repo`, `_TOKEN` credential) and the list of credential names that child processes do not receive (`credential_names`) |
| `common/shell.mh` | Wrapper of `cmd.exec`: checks `exit_code`, timeout coming from env, own codes for timeout, missing executable and missing `cwd`, limited final excerpt of the output, and a child environment without the Dracarys credentials (`env_keep` keeps the ones a call needs) |
| `common/git.mh` | Clone, fetch, pull, full SHA, `update-ref`, `archive`, commit of the empty tree, fetch of a single ref and push, a branch recreated from a commit, the staged changes and their commit with an own identity, the SHA of a remote ref and of a file's blob, the last commit of the first parents that changed a path, with a credential helper and the `GIT_TRANSIENT`/`GIT_PERMANENT` classification; a command with a remote keeps only the repository's credential |
| `common/reservations.mh` | Reservations by atomic refs of the monorepo (`Reservations`): a commit of the empty tree with the JSON content, created with `--force-with-lease=<ref>:` (one winner), renewed, moved to `in_review` and taken over after expiry by compare-and-swap, ownership checked by the instance (`DRACARYS_INSTANCE_ID`) and released by compare-and-swap; pure rules for the content, the expiry, the renewal due every TTL/3 and the outcome of a push. The ref is a parameter: Gendry's `refs/dracarys/reservations/issue-<n>` and Samwell's refs |
| `common/tar.mh` | Extraction of tar files in one place: `bsdtar`, which is `tar` on Windows |
| `common/db.mh` | The agent's SQLite (`extension data Sqlite`), chosen with `Db.open(Agent.<agent>)`, schema, WAL, UTC date and lists through `json_each`; in tests, one file per agent |
| `common/clock.mh` | Now in UTC, test offset and local time of an IANA time zone, through `time.format(zone:)` |
| `common/automations.mh` | The Raven's copy of the monorepo (`Monorepo`), an agent's copy and its bare control repository (`MonorepoCopy`, used by Gendry's `FixCopy` and by Samwell's cycle), the automation contract (`AutomationContract`) and Drogon's catalog (`Catalog`) |
| `common/github.mh` | The GitHub REST API (`GitHub`): the issues (create, list by label and state, read, labels and comments) and the pull requests (the ref of a branch, the open pull requests of a head, the list by state and head with `merged`, the creation and its 422 "already exists", as `GitHubCall` data made by `perform`), with the token read at the point of use and failures that cite the HTTP code and the message, never the token |
| `common/issues.mh` | The "Failure data" block of the fix issue (`FailureData`), the contract between its writer, Drogon, and its reader, Gendry: the four fields in order, the quoting of the values and the reading of the first section's yaml block |
| `common/a2a.mh` | The client of the Three-Eyed Raven's A2A servers (`A2a`): `message/send` and `tasks/get` over `http.post`, and the pure rule `interpret` that turns a response into an outcome (completed, in progress, 401, refusal, unknown task, transport, unexpected) |
| `common/deliveries.mh` | The pending notifications of a sender (`Deliveries`), in its own `delivery` table: recorded before any send, resent with the same `notification_id`, backoff by attempts, a 401 held until the next start; `record_as` records it with an id the sender already wrote |
| `common/ai.mh` | The AI integration of Gendry and Samwell (`Ai.fix` for Gendry's patch, `Ai.ask` for an answer in text, as Samwell's assessment uses it): the `<PREFIX>_AI_*` variables validated together (`AiConfig`), the delimited prompts, one agent per CLI (`ClaudeCli`, `CodexCli`, `CopilotCli`, `TestCli`) with only its provider's key, the Messages and Responses APIs with the diff applied by `git apply`, and the pure classification of the outcome (`AiFailure`: `Succeeded`, `Credential`, `Repeatable`, `Final`) |
| `common/tests/` | `mhl test` tests of the common tools |
| `VARIABLES.md` | Reference of the variables per agent and of the API: requiredness, format, unit, default, example and sensitivity |

### Test support

| Path | Content |
|---|---|
| `tests/support.mh` | Project root, temporary files, process `mhl run` (also with `env -i`, or with the variables in the `env:` option of `cmd.exec`) and search for values in the output and in the `--state-dir` |
| `tests/configs.mh` | Valid test configurations of the four agents and generic checks of the declarations |
| `tests/schemas.mh` | Expected tables and indexes per agent, the tables a schema no longer has (`retired`, dropped by `recreate` from the test files of earlier runs) and insertion of test rows |
| `tests/sync-support.mh` | Local bare repositories, the environment of a `raven/sync.mh` process and the reading of `sync_run` |
| `tests/drogon-support.mh` | Local monorepos with manifests and profiles, Drogon's test database and the environment of `drogon.mh` and `worker.mh` processes |
| `tests/raven-support.mh` | A real `mhl serve a2a` over `raven/a2a-drogon` on a loopback port, with the Raven's test database: start, stop and restart (`RavenServer`) |
| `tests/gendry-support.mh` | Gendry's fix flow: the test monorepo as a bare origin, the AI test script, a fake `dotnet`, credential-less settings (`FixScripts`), and the process world of the FakeGitHub, the API and `raven/a2a-gendry` with the runs of `tests/fixtures/gendry-fix.mh` (`FixWorld`); the log lines of Gendry's loop and workers (`GendryLogs`) and the background runs of `gendry/gendry.mh`, with their waits and kills (`GendryLoopWorld`) |
| `tests/samwell-support.mh` | Samwell's daily cycle (`SamwellWorld`): a local bare origin with the index and the target profile (or without it), the day's refs read and written from outside the module, credential-less settings, and the runs of `tests/fixtures/samwell-cycle.mh` (one instance, or several at once), of `tests/fixtures/samwell-selection.mh` and of `samwell/samwell.mh`, with the reading of their output; automations of each target framework committed to the origin; the FakeGitHub of the local build on port 18799 (`SamwellGitHub`), with its pull requests, faults and Samwell's test token; the fake AI CLI of the assessment and of the port (`fake_ai`: a `sh` script that records the prompt, the working folder and the names of the variables it got, and answers with a given text, a verdict for every id or an exit code; for the port, it writes the files of `port-files` in the clone, removes those of `port-delete` and answers with `port-answer`), the Windows Forms automation of the port (`winforms_automation`) and its conversion (`port_invoices`), and `no_ai`, which fails if the AI is called |
| `tests/startup.test.mh` | Process test of IN-04: `mhl run <agent>/validate.mh` with `env -i` |
| `tests/schemas.test.mh` | Schema of each agent applied twice to an empty database, one process per database (F01-CA05) |
| `tests/variables.test.mh` | `VARIABLES.md` compared with the declarations of the four `validate.mh` (F01-CA09) |
| `tests/fixtures/` | Workflows used by the process tests, also by the E2E inside the containers |

## SQLite extension

Each agent's database uses the `mhl.data.sqlite` 1.0.1 package. The extension is **not** vendored in this project: `mhl extension install` would bring only the host binary, and the project lock (`.mhl/extensions.lock`) would take precedence over the bundle, breaking the extension in the Linux container (F00-T08). The single source is the pin [`../deployment/extensions.pin.json`](../deployment/extensions.pin.json), with the sha256 `2bafa4915f9a8e94f99794ee96df59d17446c3936d1c561ce5b5470b87b73ecf` of the `packages-v1.4.0` release. Since MHL 3.2.0 the `mhl.*` ids are reserved for the official packages: `mhl extension bundle` takes the archive only when it is the one the runtime's official list pins, so the pin follows the release that the runtime lists (`packages-v1.4.0` for MHL 3.5.1).

For development, generate a local bundle and point `MHL_BUNDLED_EXTENSIONS` to it, from the repository root:

```sh
# host bundle (without --target)
mhl extension bundle src/deployment/extensions.pin.json --out "$HOME/.cache/dracarys/extensoes"
export MHL_BUNDLED_EXTENSIONS="$HOME/.cache/dracarys/extensoes"

# bundle for another platform, for example for a container
mhl extension bundle src/deployment/extensions.pin.json --out "$HOME/.cache/dracarys/extensoes-linux-arm64" --target linux/arm64
```

The accepted targets are `<os>/<arch>`: `linux/arm64`, `linux/amd64`, `windows/amd64` and `darwin/arm64`. Repeating the command with the bundle already up to date does not download again. The Docker image and the Windows installer carry the bundle next to the `mhl` binary (Phases 10 and 11).

Check with `mhl extension doctor`, run in this directory: the expected line is `ok    mhl.data.sqlite 1.0.1 (bundled with mhl)`. Without the bundle, `mhl lint` still passes, but the database tests fail with `no extension registered for kind "data"`.

The root `.gitignore` excludes `.mhl/` entirely: checkpoints, test temporary files and any extension installed by mistake.

## Verification

```sh
export MHL_BUNDLED_EXTENSIONS="$HOME/.cache/dracarys/extensoes"
cd src/agents
mhl lint .        # No problems found.
mhl test .        # exits with 0
mhl extension doctor

# startup without configuration: exits with 1 and cites every required variable
env -i PATH="$PATH" HOME="$HOME" mhl run drogon/validate.mh --env-file /dev/null; echo "exit=$?"
```

The tests run from `src/agents` or from the repository root. MHL relative paths start from the working directory, so the temporary files stay in `.mhl/test-tmp/` of that directory. The git and reservation tests create a local bare repository in `.mhl/test-tmp/git/` and `.mhl/test-tmp/reservations/` and delete it at the end; none touches a real remote or the credential vault. `.mhl/test-tmp/` is ignored by git but lies inside the project's work tree, so a git command in a temporary copy with a broken `.git` would reach the project's repository: `Git`'s guard keeps every command on a `Repository` inside its own directory, and `Monorepo.copy_state` refuses such a copy (see "External commands" below). A test helper that calls `git` directly gets the same guard by passing `Git.shell_options({dir: cwd}, cwd)` to `Shell`.

## Rules for all the code here

- **Credentials and configuration.** Read with `env()` at the point of use, inside a `tool`. Never in `var`, `const`, `mem` or workflow inputs, which go in clear text to the checkpoint (F00-T04). `Config` reads every credential with `env(name, sensitive: true)`, so the runtime masks it in every later output and in checkpoints (see [`VARIABLES.md`](VARIABLES.md#masking-of-credentials-in-the-log)). The validation messages cite the variable name and the problem, never the value.
- **External commands.** Always through `Shell.must_run` or `Shell.try_run`. The child process does not receive the credentials listed in `CommonVariables.credential_names()`: `Shell.try_run` removes them with `env_remove:`, and a call that needs one names it in `ShellOptions.env_keep`. The GitHub token never goes into the argv: `Git` passes an empty helper, which resets the system helpers, and then a helper that reads the variable named in `Repository.credential` from the environment of the `git` child, so a command with a remote keeps that credential (F00-T11). Every `Git` command run in a directory gets `GIT_CEILING_DIRECTORIES` with the parent of that directory, through `ShellOptions.env` (on every platform): git looks for the repository only in the directory itself, a bare repository or its `.git`, and a copy whose `.git` is missing or broken fails with "not a git repository" instead of acting on a repository above it. `Monorepo.copy_state` counts a copy as `valid` only when git finds its own `.git` as the git directory of its own work tree. `ShellOptions.env` never carries a credential.
- **Startup validation.** Each agent declares its variables in `<agent>/validate.mh` and documents them in [`VARIABLES.md`](VARIABLES.md); `tests/variables.test.mh` fails if the two diverge. A new credential uses `CommonVariables.credential`, with the `_TOKEN` suffix, and enters `CommonVariables.credential_names()`; the tests of the `validate.mh` files check both.
- **Databases.** Each `extension data` declaration of `mhl.data.sqlite` 1.0.1 has its own connection, and a computed `path` is evaluated on each call. There is a single declaration, `Sqlite`, whose path is `Db.path()`. A process calls `Db.open(Agent.<agent>)` before the first use of `Sqlite`; the path comes from `<AGENT>_DB` at each call, and opening another agent switches databases. The tests call `Db.open_test(Agent.<agent>)`, which switches the process to test mode, with one file per agent in `.mhl/test-tmp/db/<agent>.db`; in test mode, `Db.open` switches to that agent's test file. `mhl test .` runs every file in one process, so the tests use their own tables and drop them at the end.
- **Time zones.** `time.*` works in UTC; the local time goes through `Clock.local_time`, which converts with `time.format(instant, layout, zone: <IANA name>)`, daylight saving time included. MHL uses the host's time zone database when it has one and its embedded copy otherwise, so the conversion is the same in a container without time zone files and on Windows. An unknown name, an empty one and `Local` raise instead of falling back to UTC; `Clock.is_valid_time_zone` tries the conversion. Write names with their case: macOS accepts `america/sao_paulo`, Linux does not.
