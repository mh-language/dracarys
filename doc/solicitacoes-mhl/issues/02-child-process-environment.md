<!-- Repository: mh-language/mhl-core-runtime · Template: Feature request -->
# Control the environment of child processes in `cmd.exec`, `cmd.exec_all` and CLI agents

**Is your feature request related to a problem? Please describe.**
Every process started by `cmd.exec`, `cmd.exec_all` or a CLI `agent` inherits the whole environment of the `mhl` process, including variables loaded from `--env-file`. There is no parameter to remove, clear or set variables for the child. A workflow that holds a credential, for example a GitHub token used for `git push`, therefore leaks it to every build, test or third-party program it runs.

Tested with mhl 3.0.0 (darwin-arm64):
```mh
workflow Inherit {
    step Run {
        const r = cmd.exec(["sh", "-c", "echo [$SECRET_VALUE]"], timeout: 5s)
        log(r.stdout)
    }
}
```
```sh
printf 'SECRET_VALUE=value-from-env-file\n' > agent.env
env -i PATH="$PATH" HOME="$HOME" mhl run inherit.mh --env-file agent.env
```
It prints `[value-from-env-file]`.

**Describe the solution you'd like**
An environment parameter on `cmd.exec`, `cmd.exec_all` (per command or per batch) and the `agent` declaration, for example:
- `env: {"DOTNET_CLI_HOME": "/tmp"}`: set or override variables;
- `env_remove: ["GITHUB_TOKEN"]`: drop variables;
- `env_clear: true`: start from an empty environment, plus `env:`.

It should behave the same on Linux, macOS and Windows, without depending on `env`, `cmd.exe` or PowerShell. Values passed in `env:` stay out of logs, traces and checkpoints.

**Describe alternatives you've considered**
- Prefixing every argv with `env -u NAME …`: it works on Linux and macOS, but there is no equivalent on Windows without a shell.
- Running secret-free work in a separate `mhl` process with a reduced environment: it costs an extra process per call and duplicates configuration.

We currently accept the risk, so this is our main security gap.

**Acceptance criteria**
1. `cmd.exec(["sh","-c","echo [$SECRET_VALUE]"], env_remove: ["SECRET_VALUE"])` prints `[]` when `SECRET_VALUE` is set in the `mhl` process or in `--env-file`.
2. `env_clear: true` with `env: {"A": "1"}` leaves only `A` in the child, plus a documented minimum the OS needs.
3. The same works for each command of `cmd.exec_all` and for an `agent` with `engine: "cli/…"`.
4. The behaviour is identical on Windows.
