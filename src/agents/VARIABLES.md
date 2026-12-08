# Environment variables of the agents and the API

Reference of the variables that each agent reads at startup (F01-T09) and, in the section "API", of those that the HTTP API reads (F02-T02). Each `<agent>/validate.mh` declares its own from `common/variables.mh`, with the common ones and the domain formats, and from `common/config.mh`, with the types. The same `Config.require_valid` runs in Drogon's cycle and in the `on session_start` of the other agents' loops. The names are final since Phase 01.

With a missing or invalid variable, the agent does not start. `mhl run <agent>/validate.mh` exits with 1 and writes to stderr a single message, which cites each variable with a problem, never the value:

```text
invalid configuration at startup: DRACARYS_MONOREPO_URL: missing; DROGON_ATTEMPT_TIMEOUT: expected format: <n>ms, <n>s, <n>m or <n>h, with n an integer greater than zero (for example, 30s)
```

With a valid configuration, it exits with 0. Run it with the service's environment and without `.env`:

```sh
mhl run src/agents/drogon/validate.mh --env-file /dev/null --state-dir <service-state>
```

## How to read the tables

- **Required.** `yes` or `no`. An empty variable, or one with only spaces, counts as missing: MHL's `env()` cannot tell the two apart. Spaces at the ends of the value are ignored.
- **Default.** The value used when the optional variable is missing. `—` means no default. The parameters whose default `doc/solucao.md` leaves open (attempts, limits, timeouts, intervals and times of day) are required. The deployment templates (Phase 10) propose the values.
- **Sensitive.** `yes` for a credential. The value never goes to `var`, `const`, `mem`, workflow inputs, argv or logs, and it is read with `env(name, sensitive: true)` at the point of use, inside a `tool`. Every credential is also in `CommonVariables.credential_names()`, so child processes do not receive it (see "Credentials in child processes").

The accepted formats:

| Format | Rule |
|---|---|
| text | Any non-empty text. |
| integer ≥ m | Digits, without a `+` sign, without leading zeros and without a fraction, with a value of at least `m`. |
| duration | `<n>ms`, `<n>s`, `<n>m` or `<n>h`, with `n` an integer greater than zero and no space. No `d` and no combined units: `1h30m` is invalid, use `90m`. |
| boolean | `true` or `false`, in lowercase. |
| one of | Exactly one of the listed values, with the same case. |
| list | Items separated by commas, with no empty item. The spaces around each item are ignored. |
| time of day | `HH:MM`, from `00:00` to `23:59`. |
| time zone | IANA name of a time zone, such as `America/Sao_Paulo` or `UTC`, checked by converting an instant with `time.format(zone:)`. MHL uses the host's time zone database when it has one and its embedded copy otherwise, so the same names work on Linux, macOS, Windows and in a container without time zone files. `Local` and unknown names are invalid. Write the name with its case: Linux rejects `america/sao_paulo`, although macOS accepts it. |
| URL | Starts with one of the listed schemes and has a host. `file:///` requires an absolute path. A user or a password before the host (`https://user:token@host/…`) is refused, with its own message, because the token would go into the argv and into the messages of `git`: credentials go in the agent's `_TOKEN` variable. |
| absolute path | Starts with `/` or with a drive letter followed by `\` or `/` (`C:\Dracarys`, `D:/dracarys`). |

## Masking of credentials in the log

The MHL 3.2.0 runtime masks, as `[REDACTED]`, a value read from the environment in every later output and error, and keeps only a reference or a mask of it in checkpoints. A value is masked in two ways:

- **Automatic rule.** For `env("NAME")` when both conditions hold:
  - **Name.** Contains `TOKEN`, `SECRET`, `PASSWORD`, `PASSWD`, `PASSPHRASE` or `CREDENTIAL`, or contains `KEY` together with `API`, `ACCESS`, `PRIVATE`, `SECRET`, `CLIENT`, `ENCRYPT` or `SIGNING`.
  - **Value.** Has 6 or more characters and is not a number nor `true`, `false`, `yes`, `no`, `null` or `none`.
- **Explicit mark.** `env("NAME", sensitive: true)` masks the value whatever the name and the length, except a blank value, which is never masked. A short value is masked wherever its text appears, so a credential of 1 to 5 characters garbles the later output.

`env("NAME", "default")`, with a default, does not mask the default. Dracarys reads every variable declared as sensitive with `sensitive: true` (`Config.env_value`), without a default, in `Config.require_valid` and in `Config.read`. A blank value counts as missing.

The credentials whose name Dracarys defines still end in `_TOKEN`. The suffix stays as the naming rule and as a second net, since the automatic rule masks it by name too. `CommonVariables.credential` refuses any other suffix, and the tests of the `validate.mh` files check that every sensitive variable ends in `_TOKEN` and is in `CommonVariables.credential_names()`.

## Credentials in child processes

A command started by `cmd.exec` would receive the whole environment of `mhl`, `--env-file` included. `Shell.try_run`, the only path to `cmd.exec` in the agents, removes from the child's environment every name of `CommonVariables.credential_names()`: the agents' credentials, `MHL_SERVE_TOKEN`, `ANTHROPIC_API_KEY`, `OPENAI_API_KEY`, `CODEX_API_KEY`, `COPILOT_GITHUB_TOKEN` and the generic `GITHUB_TOKEN` and `GH_TOKEN` that a host may carry. A call that needs one names it in `ShellOptions.env_keep`, which only accepts names of that list. A `git` command with a remote keeps the variable named in `Repository.credential`, because the credential helper reads it from the environment of the `git` child. The AI CLI agents of `common/ai.mh` (`ClaudeCli`, `CodexCli`, `CopilotCli` and `TestCli`) declare the same list in `env_remove:`, minus their provider's key, so the GitHub and Raven tokens never reach them. The other variables, such as `PATH` and `HOME`, still reach the child.

## Comparison with the declarations (F01-CA09)

The tables of the sections "Common to all agents", "Drogon", "Three-Eyed Raven", "Gendry" and "Samwell Tarly" are compared with the declarations of the four `validate.mh` by `src/agents/tests/variables.test.mh`. The test checks the name, the order, the requiredness, the default and the sensitive mark. The common ones are part of each agent's declaration.

The section "API" is compared with `ApiConfiguration.Declaration` (name, order, requiredness and default) by `VariablesDocumentationTests`, in `src/api/Dracarys.Api.Tests`, because the API is C# and has no `validate.mh`.

The section "Outside the `validate.mh` declarations" stays **out of the comparison**. Its variables are not declared in any `validate.mh`: the AI provider credentials, the MHL runtime and the test variables.

## Common to all agents

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `DRACARYS_INSTANCE_ID` | yes | Instance identifier: 1 to 63 letters, digits, `.`, `-` or `_`, starting with a letter or digit. It goes into the ref reservations. | — | — | `ec2-sa-east-1a` | no |
| `DRACARYS_DATA_DIR` | yes | Absolute path of the instance's persistent directory: monorepo copies, work and candidates. | — | — | `/var/lib/dracarys` | no |
| `DRACARYS_MONOREPO_URL` | yes | `https://`, `http://` or `file://` URL of the monorepo, without user or password before the host. | — | — | `https://github.com/owner/monorepo.git` | no |
| `DRACARYS_MONOREPO` | yes | GitHub repository in the `owner/repo` format. | — | — | `owner/monorepo` | no |
| `GITHUB_API_URL` | no | `https://` or `http://` URL of the GitHub REST API. | — | `https://api.github.com` | `http://fake-github:8080` | no |

## Drogon

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `DROGON_DB` | yes | Absolute path of Drogon's SQLite, the same database that the API reads and writes. | — | — | `/var/lib/dracarys/drogon.db` | no |
| `DROGON_ENABLED_AUTOMATIONS` | yes | List of automation ids that the instance runs, as the monorepo index (`dracarys.json`) lists them. | — | — | `extract-orders,extract-orders-audit` | no |
| `DROGON_ENABLED_PROFILES` | yes | List of execution profile ids that the instance serves, as the monorepo index (`dracarys.json`) lists them. | — | — | `linux-dotnet8-x64` | no |
| `DROGON_MAX_ATTEMPTS` | yes | Integer ≥ 1, counting the initial attempt. | attempts per command | — | `2` | no |
| `DROGON_MAX_CONCURRENT` | yes | Integer ≥ 1. Global limit of the instance, added up across overlapping cycles. | running commands | — | `1` | no |
| `DROGON_ATTEMPT_TIMEOUT` | yes | Duration of each attempt, applied by `timeout -k`. | `ms`, `s`, `m` or `h` | — | `2s` | no |
| `DROGON_TIMEOUT_GRACE` | yes | Duration between the SIGTERM and the SIGKILL of `timeout -k`. | `ms`, `s`, `m` or `h` | — | `5s` | no |
| `DROGON_BUILD_TIMEOUT` | yes | Duration of the automation's build, outside the attempt timeout. | `ms`, `s`, `m` or `h` | — | `10m` | no |
| `DROGON_RETRY_FAILURES` | no | List of failure codes that go back for a new attempt. Missing: none is retried. | — | — | `TIMEOUT,APPLICATION_UNAVAILABLE` | no |
| `DROGON_ISSUE_FAILURES` | no | List of failure codes that open a fix issue. Missing: none opens. | — | — | `ELEMENT_NOT_FOUND` | no |
| `DROGON_GITHUB_TOKEN` | yes | Drogon's GitHub credential: opens issues. | — | — | `ghp_…` | yes |
| `DROGON_RAVEN_URL` | yes | `https://` or `http://` URL of the Raven's A2A server for Drogon. | — | — | `http://raven-a2a-drogon:8710` | no |
| `DROGON_RAVEN_TOKEN` | yes | Drogon's credential on the `raven-a2a-drogon` server: the same value as the `MHL_SERVE_TOKEN` of that service. | — | — | `…` | yes |
| `DROGON_HTTP_TIMEOUT` | yes | Duration of each HTTP call of Drogon's main loop: the GitHub REST API (search and creation of the fix issue) and the Raven's A2A server (`message/send` and `tasks/get`). | `ms`, `s`, `m` or `h` | — | `30s` | no |

Drogon does not schedule runs: it runs only the commands that the API writes, from `POST /v1/executions` and from the validations. A run at a set time comes from an external scheduler, such as cron or the Windows Task Scheduler, that calls `POST /v1/executions` through the gateway. That is why there is no `DROGON_SCHEDULE` and no scheduler variable. The Drogon loop waits a fixed 2 s when it has nothing to do, so there is no `DROGON_INTERVAL` either.

## Three-Eyed Raven

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `RAVEN_DB` | yes | Absolute path of the Raven's SQLite. | — | — | `/var/lib/dracarys/raven.db` | no |
| `RAVEN_BRANCH` | yes | Text: the monitored branch of the monorepo. | — | — | `main` | no |
| `RAVEN_INTERVAL` | yes | Duration between the end of a sync run and the start of the next one: the trigger of the sync. | `ms`, `s`, `m` or `h` | — | `1m` | no |
| `RAVEN_TIME_ZONE` | no | IANA time zone, validated only when defined. Reserved for a future schedule (F04-T07). | — | — | `America/Sao_Paulo` | no |
| `RAVEN_MAX_ATTEMPTS` | yes | Integer ≥ 1, counting the initial attempt. | attempts per run | — | `2` | no |
| `RAVEN_ATTEMPT_TIMEOUT` | yes | Duration of each sync attempt, applied to each `git` command of the attempt (`clone`, `fetch` or `pull`, and the local ones). | `ms`, `s`, `m` or `h` | — | `2m` | no |
| `RAVEN_RETRY_FAILURES` | no | List with items among `GIT_TRANSIENT` and `GIT_PERMANENT`: the git failure classifications that are retried. A new attempt repeats only the operation that failed (`clone`, `fetch` or `pull`). | — | `GIT_TRANSIENT` | `GIT_TRANSIENT` | no |
| `RAVEN_GITHUB_TOKEN` | yes | The Raven's GitHub credential: reads the repository and is the only one that creates pull requests: Gendry's fix pull requests and Samwell's migration pull requests. | — | — | `ghp_…` | yes |

The Raven's three A2A servers each get their own token in `MHL_SERVE_TOKEN` (see "MHL runtime").

## Gendry

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `GENDRY_DB` | yes | Absolute path of Gendry's SQLite. | — | — | `/var/lib/dracarys/gendry.db` | no |
| `GENDRY_ENABLED_AUTOMATIONS` | yes | List of automation ids that the instance fixes. | — | — | `extract-orders` | no |
| `GENDRY_BASE_BRANCH` | yes | Text: the base branch of the fixes and the target of the pull requests. | — | — | `main` | no |
| `GENDRY_MAX_ATTEMPTS` | yes | Integer ≥ 1, counting the initial attempt. An attempt that lost its reservation to another instance before the closing stage (`RESERVATION_LOST`) does not count. | attempts per issue | — | `2` | no |
| `GENDRY_MAX_CONCURRENT` | yes | Integer ≥ 1: how many worker processes the instance starts. | fixes in progress | — | `1` | no |
| `GENDRY_ATTEMPT_TIMEOUT` | yes | Duration of each fix attempt. | `ms`, `s`, `m` or `h` | — | `30m` | no |
| `GENDRY_RESERVATION_TTL` | no | Duration: how long an issue reservation lives without renewal, counted from its last renewal (`renewed_at`). The instance renews its live reservations every third of it; once it has passed, another instance may take the reservation over. A reservation in review (`in_review`) never expires. | `ms`, `s`, `m` or `h` | `30m` | `30m` | no |
| `GENDRY_AI_MODE` | no | One of `CLI` or `API`. | — | `CLI` | `CLI` | no |
| `GENDRY_AI_PROVIDER` | no | One of `claude`, `codex`, `copilot` or `test` (CLI mode) and `anthropic` or `openai` (API mode). The startup checks that the provider belongs to `GENDRY_AI_MODE` and that its credential is set (see "AI provider credentials"). `test` runs `GENDRY_AI_TEST_COMMAND` and is only for tests. | — | `claude` | `claude` | no |
| `GENDRY_AI_MODEL` | no | Text: the provider's model. Without it, the CLI uses its default model; with it, the CLI receives `--model`. Required in API mode. | — | — | `sonnet` | no |
| `GENDRY_AI_RETRY_HTTP` | no | List of HTTP status codes from 100 to 599: the answers of the provider's API that repeat until `GENDRY_MAX_ATTEMPTS` (F08-T05). `401` and `403` are credential failures and never repeat, even when listed; any other status outside the list ends the fix. | — | `503` | `429,503` | no |
| `GENDRY_AI_API_URL` | no | `https://` or `http://` base URL of the API in API mode, without user or password; the module adds `/v1/messages` (`anthropic`) or `/v1/responses` (`openai`). Without it, `https://api.anthropic.com` or `https://api.openai.com`. Not used in CLI mode. | — | — | `http://fake-ai-provider:8080` | no |
| `GENDRY_AI_TEST_COMMAND` | no | List: the argv of the provider `test`, which runs in place of a real CLI, in the working copy, with the prompt on stdin and without any credential. Required with `GENDRY_AI_PROVIDER=test` and refused with any other provider. Only for tests and the E2E (the fake CLI `src/tests/fake-ai/fake-cli.mh`, with its `--state-dir` outside the working copy; the E2E runs it through its wrapper `fake-cli.sh`, which also records its cwd and the issue's labels, see `src/tests/e2e/compose.test.yml`); never in production. | — | — | `mhl,run,/opt/dracarys/tests/fake-ai/fake-cli.mh,--env-file,/dev/null,--state-dir,/tmp/fake-cli` | no |
| `GENDRY_GITHUB_TOKEN` | yes | Gendry's GitHub credential: updates issues and publishes branches. | — | — | `ghp_…` | yes |
| `GENDRY_API_URL` | yes | `https://` or `http://` URL of the Dracarys API, for the validation of the candidate. | — | — | `http://api:8080` | no |
| `GENDRY_RAVEN_URL` | yes | `https://` or `http://` URL of the Raven's A2A server for Gendry. | — | — | `http://raven-a2a-gendry:8711` | no |
| `GENDRY_RAVEN_TOKEN` | yes | Gendry's credential on the `raven-a2a-gendry` server. | — | — | `…` | yes |

## Samwell Tarly

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `SAMWELL_DB` | yes | Absolute path of Samwell's SQLite. | — | — | `/var/lib/dracarys/samwell.db` | no |
| `SAMWELL_ENABLED` | no | Boolean. With `false`, the daily cycle does not run, and the startup passes on any system. With `true`, the instance must run on Linux (`os.platform()`): the checks of a migration run on the Linux target profile, so elsewhere the startup fails with `SAMWELL_ENABLED: Samwell runs only on Linux, …`. On the Windows installation, Samwell stays disabled. | — | `false` | `true` | no |
| `SAMWELL_DAILY_TIME` | yes | `HH:MM` time of day of the daily cycle. | local time of `SAMWELL_TIME_ZONE` | — | `10:00` | no |
| `SAMWELL_TIME_ZONE` | yes | IANA time zone of the monorepo, which defines the local date of the cycle. | — | — | `America/Sao_Paulo` | no |
| `SAMWELL_ELIGIBLE_AUTOMATIONS` | yes | List of automation ids that Samwell may migrate, as the monorepo index (`dracarys.json`) lists them. The daily selection takes only the legacy ones: the oldest target framework of the project of the manifest is the .NET Framework, a `netcoreappX.Y` or a `netX.Y` older than `SAMWELL_TARGET_DOTNET`; an id that the index of `SAMWELL_BASE_BRANCH` does not list gets a warning line and is left out. | — | — | `extract-orders-legacy` | no |
| `SAMWELL_BASE_BRANCH` | yes | Text: the base branch of the migrations. The migration branch `migration/<automation>/<commit>` starts from its tip, and the pull request targets it. | — | — | `main` | no |
| `SAMWELL_TARGET_DOTNET` | yes | TargetFramework `netX.Y`. The operator chooses a supported LTS version of modern .NET; the validation checks only the format, and the daily selection fails when it is not a modern .NET (`net5.0` or later). | — | — | `net10.0` | no |
| `SAMWELL_TARGET_PROFILE` | yes | Profile id of the monorepo index (`dracarys.json`): letters, digits, `.`, `-` or `_`, starting with a letter or digit. The Linux profile that the migrated automation gets in its manifest, where the candidate is built, tested and analyzed (CA1416). The startup checks only the format; the daily cycle checks that the index of `SAMWELL_BASE_BRANCH` lists it with `os: linux` and the runtime of `SAMWELL_TARGET_DOTNET`. | — | — | `linux-dotnet10-x64` | no |
| `SAMWELL_AI_MODE` | no | One of `CLI` or `API`. | — | `CLI` | `CLI` | no |
| `SAMWELL_AI_PROVIDER` | no | One of `claude`, `codex`, `copilot` or `test` (CLI mode) and `anthropic` or `openai` (API mode), with Gendry's AI module (`common/ai.mh`). With `SAMWELL_ENABLED=true`, the startup checks that the provider belongs to `SAMWELL_AI_MODE` and that its credential, Samwell's own, is set (see "AI provider credentials"); a disabled Samwell needs no AI credential. The assessment (F09-T04) asks it only about the dependencies outside its catalog. `test` runs `SAMWELL_AI_TEST_COMMAND` and is only for tests. | — | `claude` | `claude` | no |
| `SAMWELL_AI_MODEL` | no | Text: the provider's model. Without it, the CLI uses its default model; with it, the CLI receives `--model`. Required in API mode. | — | — | `sonnet` | no |
| `SAMWELL_AI_RETRY_HTTP` | no | List of HTTP status codes from 100 to 599: the answers of the provider's API that repeat. The assessment tries the stage 3 times, 60 s apart, before the cycle ends `failed`. `401` and `403` are credential failures and never repeat, even when listed; any other status outside the list ends the cycle `failed`. | — | `503` | `429,503` | no |
| `SAMWELL_AI_API_URL` | no | `https://` or `http://` base URL of the API in API mode, without user or password; the module adds `/v1/messages` (`anthropic`) or `/v1/responses` (`openai`). Without it, `https://api.anthropic.com` or `https://api.openai.com`. Not used in CLI mode. | — | — | `http://fake-ai-provider:8080` | no |
| `SAMWELL_AI_TEST_COMMAND` | no | List: the argv of the provider `test`, which runs in place of a real CLI, in the empty working directory of the call, with the prompt on stdin and without any credential. Required with `SAMWELL_AI_PROVIDER=test` and refused with any other provider. Only for tests and the E2E; never in production. | — | — | `sh,/opt/dracarys/tests/fake-ai/samwell-ai.sh` | no |
| `SAMWELL_AI_TIMEOUT` | no | Duration: the longest time of one call to the AI (a CLI run or an API request). A call that passes it is a repeatable failure (`AI_TIMEOUT`). | `ms`, `s`, `m` or `h` | `30m` | `30m` | no |
| `SAMWELL_GITHUB_TOKEN` | yes | Samwell's GitHub credential: pushes the migration branches and the reservation refs and reads the pull requests. It never creates pull requests: the Raven opens them. | — | — | `ghp_…` | yes |
| `SAMWELL_RAVEN_URL` | yes | `https://` or `http://` URL of the Raven's A2A server for Samwell. | — | — | `http://raven-a2a-samwell:8712` | no |
| `SAMWELL_RAVEN_TOKEN` | yes | Samwell's credential on the `raven-a2a-samwell` server. | — | — | `…` | yes |

## API

The HTTP API (`src/api/Dracarys.Api`, C#) is not an MHL agent and has no `validate.mh`. It validates these variables at startup with the agents' rules: an empty value, or one with only spaces, counts as missing; the spaces at the ends are ignored; the message cites each variable with a problem, never the value. With a missing or invalid variable, the API does not start: `dotnet Dracarys.Api.dll` exits with 1 and writes to stderr a single message:

```text
invalid configuration at startup: DRACARYS_API_DB: missing; DRACARYS_API_IDEMPOTENCY_RETENTION: expected format: <n>ms, <n>s, <n>m or <n>h, with n an integer greater than zero (for example, 30s)
```

| Name | Required | Type and format | Unit | Default | Example | Sensitive |
|---|---|---|---|---|---|---|
| `DRACARYS_API_DB` | yes | Absolute path of Drogon's SQLite, the same file as `DROGON_DB`. The API opens it for reading and writing in WAL mode, never creates it and never creates tables. While the file or its tables are missing, it answers 503 `PERSISTENCE_UNAVAILABLE`. | — | — | `/var/lib/dracarys/drogon.db` | no |
| `DRACARYS_DATA_DIR` | yes | Absolute path of the instance's persistent directory, the same as the agents'. A validation request needs `candidates/<candidate_version_id>.tar` in it. | — | — | `/var/lib/dracarys` | no |
| `DRACARYS_API_IDEMPOTENCY_RETENTION` | no | Duration of the retention window of an `Idempotency-Key`. Within it, the same key with the same content on the same operation returns the original id, and with other content 409 `IDEMPOTENCY_CONFLICT`; after it, the key can be reused. | `ms`, `s`, `m` or `h` | `24h` | `24h` | no |
| `ASPNETCORE_URLS` | yes | One or more `http://` or `https://` URLs separated by `;`, where Kestrel listens. Required, so that the address never depends on a default of the host or of the image. | — | — | `http://+:8080` | no |

The API has no credential: it accepts requests without authentication, and the gateway in front of it authenticates when the environment requires it.

## Outside the `validate.mh` declarations

The variables of this section are not declared in any `validate.mh` and stay out of the F01-CA09 comparison.

### AI provider credentials

Not declared in `validate.mh`: the name depends on `*_AI_PROVIDER`, and the names are fixed by the provider. The startup requires only the chosen provider's credential (`AiConfig.problems` in `common/ai.mh`, F08-T03), reads only that one, with `sensitive: true`, and reports it as `<NAME>: missing (required by the AI provider <provider>)`. The provider `test` needs none. Gendry and Samwell each get their own credential, in their own service's environment. Samwell requires and reads it only with `SAMWELL_ENABLED=true`: a disabled Samwell never calls the AI and gets no AI credential, and its startup checks only the format of each `SAMWELL_AI_*` variable (minimal credentials, decision of 2026-12-08). They are in `CommonVariables.credential_names()`: the CLI agents of `common/ai.mh` keep only their own key in `env_remove:`, and the API mode reads its key at the point of use and sends it only in the request header (`x-api-key` or `Authorization`).

| Name | Used with | Sensitive | Masked in the log |
|---|---|---|---|
| `ANTHROPIC_API_KEY` | `claude` (Claude Code CLI) and `anthropic` (Messages API) | yes | yes: the name has `API` and `KEY` |
| `CODEX_API_KEY` | `codex` (Codex CLI) | yes | yes: the name has `API` and `KEY` |
| `COPILOT_GITHUB_TOKEN` | `copilot` (Copilot CLI) | yes | yes: the name has `TOKEN` |
| `OPENAI_API_KEY` | `openai` (Responses API) | yes | yes: the name has `API` and `KEY` |

### MHL runtime

| Name | Where | Description | Sensitive |
|---|---|---|---|
| `MHL_SERVE_TOKEN` | services `raven-a2a-drogon`, `raven-a2a-gendry` and `raven-a2a-samwell` (Phase 07) | Token required by `mhl serve a2a`, in the service's environment and never in `--token`. Each server has its own, equal to the sender's `*_RAVEN_TOKEN`. | yes |
| `MHL_BUNDLED_EXTENSIONS` | development and image | Directory of the extension bundle generated from `src/deployment/extensions.pin.json` (see `README.md`). | no |

### Test variables

Only for tests. Never define them in production.

| Name | Read by | Format | Effect |
|---|---|---|---|
| `DRACARYS_CLOCK_OFFSET` | `common/clock.mh` | Integer with an optional sign followed by `s`, `m`, `h` or `d` (`-3h`, `90m`, `2d`) | Shifts the clock of `Clock.now_utc` and `Db.now`. Missing: the system clock. Invalid: reading the clock fails, without citing the value. |
| `DRACARYS_TEST_TIMEOUT` | `tests/fixtures/shell-timeout.mh` | duration | Timeout of the `Shell` process test (F01-CA06). |
| `DRACARYS_TEST_SCENARIO` | `tests/fixtures/db-open.mh` | `no_open` or `switch` | Chooses the scenario of the `Db` process test: without `Db.open`, or switching from Drogon's database to the Raven's and back. |
| `DRACARYS_TEST_AGENT` | `tests/fixtures/schema-apply.mh` | `Drogon`, `Raven`, `Gendry` or `Samwell` | Chooses the schema of the F01-CA05 process test. |
| `DRACARYS_MAX_CYCLES` | `raven/sync.mh` (`SyncLoop`), `drogon/drogon.mh` (`DrogonLoop`) and `samwell/samwell.mh` (`SamwellLoop`) | integer ≥ 1 | Ends the loop with `break`, and exit code 0, after that many iterations. Missing: the loop does not end. Invalid: the startup fails, like the other variables. |
| `DRACARYS_TEST_PLATFORM` | `drogon/lib/execution.mh` (`WorkerSettings`), validated also by `drogon/drogon.mh` | `linux`, `windows` or `darwin` | Replaces `os.platform()` in the profile check and in the choice of the attempt timeout, so that the Linux path (GNU `timeout`) runs on a development host with fake `dotnet` and `timeout` first in `PATH`. Missing or empty: the host's platform. Invalid: the startup fails, like the other variables. |
