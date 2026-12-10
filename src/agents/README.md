# Dracarys agents (MHL)

MHL project of the Three-Eyed Raven and of the common tools. The runtime is **MHL 3.5.1** (`mhl version`), recorded in `mhlproj.json`.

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
| [Three-Eyed Raven](raven/README.md) | `raven/sync.mh` | the sync loop (`loop workflow RavenSync`) |
| | `raven/validate.mh` | the startup validation, before `raven/sync.mh` (`workflow ValidateRaven`) |

Every `mhl run` starts with `--env-file` pointing to an empty file and its own `--state-dir`. The commands are in the Raven's README.

### Common tools

| Path | Content |
|---|---|
| `common/config.mh` | Typed declaration of the environment variables, pure rule `problems(declaration, raw)` and `require_valid(declaration)` |
| `common/variables.mh` | Variables common to every agent, domain formats (absolute path, `owner/repo`, `_TOKEN` credential), the `owner/repo` pattern that `GitHub` also checks (`repository_pattern`) and the list of credential names that child processes do not receive (`credential_names`) |
| `common/shell.mh` | Wrapper of `cmd.exec`: checks `exit_code`, timeout coming from env, own codes for timeout, missing executable and missing `cwd`, limited final excerpt of the output, and a child environment without the Dracarys credentials (`env_keep` keeps the ones a call needs) |
| `common/git.mh` | Clone, fetch, pull, full SHA, `update-ref`, the entries, files and blobs of a commit, fetch of a single ref, the SHA of a remote ref and of a file's blob and push, with a credential helper and the `GIT_TRANSIENT`/`GIT_PERMANENT` classification; a command with a remote keeps only the repository's credential |
| `common/db.mh` | The agent's SQLite (`extension data Sqlite`), chosen with `Db.open(Agent.<agent>)`, schema, WAL, UTC date and JSON lists; in tests, one file per agent |
| `common/clock.mh` | Now in UTC, with the test offset |
| `common/monorepo.mh` | The Raven's copy of the monorepo (`Monorepo`): its path, its state (`missing`, `valid` or `corrupt`, valid only when its `.git` is its own) and the available version in `refs/dracarys/available` |
| `common/automation-contract.mh` | The minimal automation contract (`AutomationContract`): the rules of the index, the manifest and the profile, and the formatter that writes them |
| `common/github.mh` | The GitHub REST API of the pull requests (`GitHub`): the ref of a branch, the open pull requests of a head, the list by state and head with `merged`, the creation and its 422 "already exists" (`is_duplicate_pull`), as `GitHubCall` data made by `perform`, with the token read at the point of use and failures that cite the HTTP code and the message, never the token |
| `common/tests/` | `mhl test` tests of the common tools |
| `VARIABLES.md` | Reference of the Raven's variables: requiredness, format, unit, default, example and sensitivity |

### Test support

| Path | Content |
|---|---|
| `tests/support.mh` | Project root, temporary files, process `mhl run` (also with `env -i`, or with the variables in the `env:` option of `cmd.exec`) and search for values in the output and in the `--state-dir` |
| `tests/configs.mh` | Valid test configuration of the Raven and generic checks of the declarations |
| `tests/schemas.mh` | Expected tables and indexes per agent, the tables a schema no longer has (`retired`, dropped by `recreate` from the test files of earlier runs) and insertion of test rows |
| `tests/sync-support.mh` | Local bare repositories, the environment of a `raven/sync.mh` process and the reading of `sync_run` |
| `tests/startup.test.mh` | Process test of IN-04: `mhl run raven/validate.mh` with `env -i` |
| `tests/schemas.test.mh` | The Raven's schema applied twice to an empty database, in a process of its own (F01-CA05) |
| `tests/variables.test.mh` | `VARIABLES.md` compared with the declaration of `RavenConfig`, in `raven/lib/raven-config.mh` (F01-CA09) |
| `tests/fixtures/` | Workflows used by the process tests |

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

The accepted targets are `<os>/<arch>`: `linux/arm64`, `linux/amd64`, `windows/amd64` and `darwin/arm64`. Repeating the command with the bundle already up to date does not download again.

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
env -i PATH="$PATH" HOME="$HOME" mhl run raven/validate.mh --env-file /dev/null; echo "exit=$?"
```

The tests run from `src/agents` or from the repository root. MHL relative paths start from the working directory, so the temporary files stay in `.mhl/test-tmp/` of that directory. The git tests create a local bare repository in `.mhl/test-tmp/git/` and delete it at the end; none touches a real remote or the credential vault. `.mhl/test-tmp/` is ignored by git but lies inside the project's work tree, so a git command in a temporary copy with a broken `.git` would reach the project's repository: `Git`'s guard keeps every command on a `Repository` inside its own directory, and `Monorepo.copy_state` refuses such a copy (see "External commands" below). A test helper that calls `git` directly gets the same guard by passing `Git.shell_options({dir: cwd}, cwd)` to `Shell`.

## Rules for all the code here

- **Credentials and configuration.** Read with `env()` at the point of use, inside a `tool`. Never in `var`, `const`, `mem` or workflow inputs, which go in clear text to the checkpoint (F00-T04). `Config` reads every credential with `env(name, sensitive: true)`, so the runtime masks it in every later output and in checkpoints (see [`VARIABLES.md`](VARIABLES.md#masking-of-credentials-in-the-log)). The validation messages cite the variable name and the problem, never the value.
- **External commands.** Always through `Shell.must_run` or `Shell.try_run`. The child process does not receive the credentials listed in `CommonVariables.credential_names()`: `Shell.try_run` removes them with `env_remove:`, and a call that needs one names it in `ShellOptions.env_keep`. The GitHub token never goes into the argv: `Git` passes an empty helper, which resets the system helpers, and then a helper that reads the variable named in `Repository.credential` from the environment of the `git` child, so a command with a remote keeps that credential (F00-T11). Every `Git` command run in a directory gets `GIT_CEILING_DIRECTORIES` with the parent of that directory, through `ShellOptions.env` (on every platform): git looks for the repository only in the directory itself, a bare repository or its `.git`, and a copy whose `.git` is missing or broken fails with "not a git repository" instead of acting on a repository above it. `Monorepo.copy_state` counts a copy as `valid` only when git finds its own `.git` as the git directory of its own work tree. `ShellOptions.env` never carries a credential.
- **Startup validation.** The Raven declares its variables in `RavenConfig` (`raven/lib/raven-config.mh`), checks them at startup in `raven/validate.mh` and documents them in [`VARIABLES.md`](VARIABLES.md); `tests/variables.test.mh` fails if the declaration and the document diverge. A new credential uses `CommonVariables.credential`, with the `_TOKEN` suffix, and enters `CommonVariables.credential_names()`; the tests of `RavenConfig` check both.
- **Databases.** Each `extension data` declaration of `mhl.data.sqlite` 1.0.1 has its own connection, and a computed `path` is evaluated on each call. There is a single declaration, `Sqlite`, whose path is `Db.path()`. A process calls `Db.open(Agent.<agent>)` before the first use of `Sqlite`; the path comes from `<AGENT>_DB` at each call. Since the scope cut of 2026-12-09 the only agent is the Raven (`RAVEN_DB`). The tests call `Db.open_test(Agent.<agent>)`, which switches the process to test mode, with one file per agent in `.mhl/test-tmp/db/<agent>.db`; in test mode, `Db.open` switches to that agent's test file. `mhl test .` runs every file in one process, so the tests use their own tables and drop them at the end.
- **Time.** `time.*` works in UTC, and the agents read the current instant through `Clock.now_utc`, which `DRACARYS_CLOCK_OFFSET` shifts in tests.
