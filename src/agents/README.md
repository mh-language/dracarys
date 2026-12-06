# Dracarys agents (MHL)

MHL project of the four agents (Drogon, Three-Eyed Raven, Gendry and Samwell Tarly), of the common tools and of operations. The runtime is **MHL 3.1.0** (`mhl version`), recorded in `mhlproj.json`.

## Layout

| Path | Content |
|---|---|
| `common/config.mh` | Typed declaration of the environment variables, pure rule `problems(declaration, raw)` and `require_valid(declaration)` |
| `common/shell.mh` | Wrapper of `cmd.exec`: checks `exit_code`, timeout coming from env, own codes for timeout, missing executable and missing `cwd`, limited final excerpt of the output, and a child environment without the Dracarys credentials (`env_keep` keeps the ones a call needs) |
| `common/git.mh` | Clone, fetch, pull, full SHA, `update-ref`, `archive` + `tar` and push, with a credential helper and the `GIT_TRANSIENT`/`GIT_PERMANENT` classification; a command with a remote keeps only the repository's credential |
| `common/db.mh` | The agent's SQLite (`extension data Sqlite`), chosen with `Db.open(Agent.<agent>)`, schema, WAL, UTC date and lists through `json_each`; in tests, one file per agent |
| `common/clock.mh` | Now in UTC, test offset and local time of an IANA time zone, through `time.format(zone:)` |
| `common/variables.mh` | Variables common to the four agents, domain formats (absolute path, identifier, `owner/repo`, `_TOKEN` credential) and the list of credential names that child processes do not receive (`credential_names`) |
| `common/*.test.mh` | `mhl test` tests of the common tools |
| `<agent>/schema.sql` | SQLite schema of each agent (`drogon`, `raven`, `gendry`, `samwell`), idempotent; Drogon's is the single source of the API tables |
| `<agent>/validate.mh` | Startup validation: the declaration of the agent's variables (`<Agent>Config`) and a workflow that only validates and exits |
| `raven/sync-tools.mh` | The Three-Eyed Raven's sync (F04): state of the copy, available version, the run with its attempts (`Sync`), the `sync_run` records (`SyncRuns`) and the support of the loop (`SyncLoop`) |
| `raven/sync.mh` | The sync daemon (`loop workflow RavenSync`), the `raven-sync` service |
| `<agent>/*.test.mh` | Tests of the pure rule of `validate.mh`, of the schema constraints and of the agent's tools; `raven/sync.test.mh` runs the loop as a process |
| `VARIABLES.md` | Reference of the variables per agent and of the API: requiredness, format, unit, default, example and sensitivity |
| `tests/support.mh` | Test support: project root, temporary files, process `mhl run` (also with `env -i`, or with the variables in the `env:` option of `cmd.exec`) and search for values in the output and in the `--state-dir` |
| `tests/configs.mh` | Valid test configurations of the four agents and generic checks of the declarations |
| `tests/schemas.mh` | Expected tables and indexes per agent and insertion of test rows |
| `tests/startup.test.mh` | Process test of IN-04: `mhl run <agent>/validate.mh` with `env -i` |
| `tests/schemas.test.mh` | Schema of each agent applied twice to an empty database, one process per database (F01-CA05) |
| `tests/variables.test.mh` | `VARIABLES.md` compared with the declarations of the four `validate.mh` (F01-CA09) |
| `tests/sync-support.mh` | Support of the sync tests: local bare repositories, the environment of a `raven/sync.mh` process and the reading of `sync_run` |
| `tests/fixtures/` | Workflows used by the process tests |

## SQLite extension

Each agent's database uses the `mhl.data.sqlite` 1.0.1 package. The extension is **not** vendored in this project: `mhl extension install` would bring only the host binary, and the project lock (`.mhl/extensions.lock`) would take precedence over the bundle, breaking the extension in the Linux container (F00-T08). The single source is the pin [`../deployment/extensions.pin.json`](../deployment/extensions.pin.json), with the sha256 `fd50dfc293de380b151d6f5a837fa0673baa44763d5b34efe3a31d45228dc03b` of the `packages-v1.1.1` release.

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

The tests run from `src/agents` or from the repository root. MHL relative paths start from the working directory, so the temporary files stay in `.mhl/test-tmp/` of that directory. The git tests create a local bare repository in `.mhl/test-tmp/git/` and delete it at the end; none touches a real remote or the credential vault.

## Rules for all the code here

- **Credentials and configuration.** Read with `env()` at the point of use, inside a `tool`. Never in `var`, `const`, `mem` or workflow inputs, which go in clear text to the checkpoint (F00-T04). `Config` reads every credential with `env(name, sensitive: true)`, so the runtime masks it in every later output and in checkpoints (see [`VARIABLES.md`](VARIABLES.md#masking-of-credentials-in-the-log)). The validation messages cite the variable name and the problem, never the value.
- **External commands.** Always through `Shell.must_run` or `Shell.try_run`. The child process does not receive the credentials listed in `CommonVariables.credential_names()`: `Shell.try_run` removes them with `env_remove:`, and a call that needs one names it in `ShellOptions.env_keep`. The GitHub token never goes into the argv: `Git` passes an empty helper, which resets the system helpers, and then a helper that reads the variable named in `Repository.credential` from the environment of the `git` child, so a command with a remote keeps that credential (F00-T11).
- **Startup validation.** Each agent declares its variables in `<agent>/validate.mh` and documents them in [`VARIABLES.md`](VARIABLES.md); `tests/variables.test.mh` fails if the two diverge. A new credential uses `CommonVariables.credential`, with the `_TOKEN` suffix, and enters `CommonVariables.credential_names()`; the tests of the `validate.mh` files check both.
- **Databases.** Each `extension data` declaration of `mhl.data.sqlite` 1.0.1 has its own connection, and a computed `path` is evaluated on each call. There is a single declaration, `Sqlite`, whose path is `Db.path()`. A process calls `Db.open(Agent.<agent>)` before the first use of `Sqlite`; the path comes from `<AGENT>_DB` at each call, and opening another agent switches databases. The tests call `Db.open_test(Agent.<agent>)`, which switches the process to test mode, with one file per agent in `.mhl/test-tmp/db/<agent>.db`; in test mode, `Db.open` switches to that agent's test file. `mhl test .` runs every file in one process, so the tests use their own tables and drop them at the end.
- **Time zones.** `time.*` works in UTC; the local time goes through `Clock.local_time`, which converts with `time.format(instant, layout, zone: <IANA name>)`, daylight saving time included. MHL uses the host's time zone database when it has one and its embedded copy otherwise, so the conversion is the same in a container without time zone files and on Windows. An unknown name, an empty one and `Local` raise instead of falling back to UTC; `Clock.is_valid_time_zone` tries the conversion. Write names with their case: macOS accepts `america/sao_paulo`, Linux does not.
