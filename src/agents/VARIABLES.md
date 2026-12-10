# Environment variables of the Three-Eyed Raven

Reference of the variables that the Three-Eyed Raven reads at startup (F01-T09). `RavenConfig` (`raven/lib/raven-config.mh`) declares them from `common/variables.mh`, with the common ones and the domain formats, and from `common/config.mh`, with the types. `raven/validate.mh` checks that declaration at startup with `Config.require_valid`, and the same check runs in the `on session_start` of the sync loop.

With a missing or invalid variable, the Raven does not start. `mhl run raven/validate.mh` exits with 1 and writes to stderr a single message, which cites each variable with a problem, never the value:

```text
invalid configuration at startup: DRACARYS_MONOREPO_URL: missing; RAVEN_ATTEMPT_TIMEOUT: expected format: <n>ms, <n>s, <n>m or <n>h, with n an integer greater than zero (for example, 30s)
```

With a valid configuration, it exits with 0. Run it with the service's environment and without `.env`:

```sh
mhl run src/agents/raven/validate.mh --env-file /dev/null --state-dir <service-state>
```

## How to read the tables

- **Required.** `yes` or `no`. An empty variable, or one with only spaces, counts as missing: MHL's `env()` cannot tell the two apart. Spaces at the ends of the value are ignored.
- **Default.** The value used when the optional variable is missing. `—` means no default. The parameters whose default `doc/solucao.md` leaves open (attempts, timeouts and intervals) are required.
- **Sensitive.** `yes` for a credential. The value never goes to `var`, `const`, `mem`, workflow inputs, argv or logs, and it is read with `env(name, sensitive: true)` at the point of use, inside a `tool`. Every credential is also in `CommonVariables.credential_names()`, so child processes do not receive it (see "Credentials in child processes").

The accepted formats:

| Format | Rule |
|---|---|
| text | Any non-empty text. |
| integer ≥ m | Digits, without a `+` sign, without leading zeros and without a fraction, with a value of at least `m`. |
| duration | `<n>ms`, `<n>s`, `<n>m` or `<n>h`, with `n` an integer greater than zero and no space. No `d` and no combined units: `1h30m` is invalid, use `90m`. |
| list | Items separated by commas, with no empty item. The spaces around each item are ignored. |
| URL | Starts with one of the listed schemes and has a host. `file:///` requires an absolute path. A user or a password before the host (`https://user:token@host/…`) is refused, with its own message, because the token would go into the argv and into the messages of `git`: credentials go in the agent's `_TOKEN` variable. |
| absolute path | Starts with `/` or with a drive letter followed by `\` or `/` (`C:\Dracarys`, `D:/dracarys`). |

## Masking of credentials in the log

The MHL 3.5.1 runtime masks, as `[REDACTED]`, a value read from the environment in every later output and error, and keeps only a reference or a mask of it in checkpoints. A value is masked in two ways:

- **Automatic rule.** For `env("NAME")` when both conditions hold:
  - **Name.** Contains `TOKEN`, `SECRET`, `PASSWORD`, `PASSWD`, `PASSPHRASE` or `CREDENTIAL`, or contains `KEY` together with `API`, `ACCESS`, `PRIVATE`, `SECRET`, `CLIENT`, `ENCRYPT` or `SIGNING`.
  - **Value.** Has 6 or more characters and is not a number nor `true`, `false`, `yes`, `no`, `null` or `none`.
- **Explicit mark.** `env("NAME", sensitive: true)` masks the value whatever the name and the length, except a blank value, which is never masked. A short value is masked wherever its text appears, so a credential of 1 to 5 characters garbles the later output.

`env("NAME", "default")`, with a default, does not mask the default. Dracarys reads every variable declared as sensitive with `sensitive: true` (`Config.env_value`), without a default, in `Config.require_valid` and in `Config.read`. A blank value counts as missing.

The credentials whose name Dracarys defines still end in `_TOKEN`. The suffix stays as the naming rule and as a second net, since the automatic rule masks it by name too. `CommonVariables.credential` refuses any other suffix, and the tests of `RavenConfig` check that every sensitive variable ends in `_TOKEN` and is in `CommonVariables.credential_names()`.

## Credentials in child processes

A command started by `cmd.exec` would receive the whole environment of `mhl`, `--env-file` included. `Shell.try_run`, the only path to `cmd.exec` in the agents, removes from the child's environment every name of `CommonVariables.credential_names()`: `RAVEN_GITHUB_TOKEN` and the generic `GITHUB_TOKEN` and `GH_TOKEN` that a host may carry. A call that needs one names it in `ShellOptions.env_keep`, which only accepts names of that list. A `git` command with a remote keeps the variable named in `Repository.credential`, because the credential helper reads it from the environment of the `git` child. The other variables, such as `PATH` and `HOME`, still reach the child.

## Comparison with the declarations (F01-CA09)

The tables of the sections "Common to all agents" and "Three-Eyed Raven" are compared with the declaration of `RavenConfig` (`raven/lib/raven-config.mh`) by `src/agents/tests/variables.test.mh`. The test checks the name, the order, the requiredness, the default and the sensitive mark. The common ones are part of the Raven's declaration.

## Common to all agents

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `DRACARYS_DATA_DIR` | yes | Absolute path of the instance's persistent directory, which holds the copy of the monorepo. | — | — | `/var/lib/dracarys` | no |
| `DRACARYS_MONOREPO_URL` | yes | `https://`, `http://` or `file://` URL of the monorepo, without user or password before the host. | — | — | `https://github.com/owner/monorepo.git` | no |
| `DRACARYS_MONOREPO` | yes | GitHub repository in the `owner/repo` format. | — | — | `owner/monorepo` | no |
| `GITHUB_API_URL` | no | `https://` or `http://` URL of the GitHub REST API. | — | `https://api.github.com` | `http://fake-github:8080` | no |

## Three-Eyed Raven

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `RAVEN_DB` | yes | Absolute path of the Raven's SQLite. | — | — | `/var/lib/dracarys/raven.db` | no |
| `RAVEN_BRANCH` | yes | Text: the monitored branch of the monorepo. | — | — | `main` | no |
| `RAVEN_INTERVAL` | yes | Duration between the end of a sync run and the start of the next one: the trigger of the sync. | `ms`, `s`, `m` or `h` | — | `1m` | no |
| `RAVEN_MAX_ATTEMPTS` | yes | Integer ≥ 1, counting the initial attempt. | attempts per run | — | `2` | no |
| `RAVEN_ATTEMPT_TIMEOUT` | yes | Duration of each sync attempt, applied to each `git` command of the attempt (`clone`, `fetch` or `pull`, and the local ones). | `ms`, `s`, `m` or `h` | — | `2m` | no |
| `RAVEN_RETRY_FAILURES` | no | List with items among `GIT_TRANSIENT` and `GIT_PERMANENT`: the git failure classifications that are retried. A new attempt repeats only the operation that failed (`clone`, `fetch` or `pull`). | — | `GIT_TRANSIENT` | `GIT_TRANSIENT` | no |
| `RAVEN_GITHUB_TOKEN` | yes | The Raven's GitHub credential: reads the repository and opens the classification pull requests. | — | — | `ghp_…` | yes |

## Outside the `RavenConfig` declaration

The variables of this section are not declared in `RavenConfig` (`raven/lib/raven-config.mh`) and stay out of the F01-CA09 comparison.

### MHL runtime

| Name | Where | Description | Sensitive |
|---|---|---|---|
| `MHL_BUNDLED_EXTENSIONS` | development and image | Directory of the extension bundle generated from `src/deployment/extensions.pin.json` (see `README.md`). | no |

### Test variables

Only for tests. Never define them in production.

| Name | Read by | Format | Effect |
|---|---|---|---|
| `DRACARYS_CLOCK_OFFSET` | `common/clock.mh` | Integer with an optional sign followed by `s`, `m`, `h` or `d` (`-3h`, `90m`, `2d`) | Shifts the clock of `Clock.now_utc` and `Db.now`. Missing: the system clock. Invalid: reading the clock fails, without citing the value. |
| `DRACARYS_TEST_TIMEOUT` | `tests/fixtures/shell-timeout.mh` | duration | Timeout of the `Shell` process test (F01-CA06). |
| `DRACARYS_TEST_SCENARIO` | `tests/fixtures/db-open.mh` | `no_open` | Chooses the scenario of the `Db` process test: using `Sqlite` without `Db.open`. Missing: the fixture opens the database first. |
| `DRACARYS_TEST_AGENT` | `tests/fixtures/schema-apply.mh` | `Raven` | Chooses the schema of the F01-CA05 process test. |
| `DRACARYS_MAX_CYCLES` | `raven/sync.mh` (`SyncLoop`) | integer ≥ 1 | Ends the loop with `break`, and exit code 0, after that many iterations. Missing: the loop does not end. Invalid: the startup fails, like the other variables. |
