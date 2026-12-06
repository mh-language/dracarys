<!-- Repository: mh-language/mhl-core-runtime · Template: Feature request -->
# `cmd.exec_all`: return a per-command result when one command times out

**Is your feature request related to a problem? Please describe.**
When one command of `cmd.exec_all` exceeds `timeout:`, the whole call throws. The results of the other commands are lost, including the ones that had already finished. `spawn` only accepts `<Agent>.run(...)`, so there is no other way to run shell commands in parallel and handle each one on its own.

Tested with mhl 3.0.0 (darwin-arm64):
```mh
workflow Batch {
    step Run {
        const rs = cmd.exec_all([
            ["sh", "-c", "echo fast"],
            ["sh", "-c", "sleep 5; echo slow"],
            ["sh", "-c", "exit 4"]
        ], timeout: 2s)
        log(rs)
    }
}
```
The step fails with:
```text
cmd.exec_all[1]: cmd.exec ["sh" "-c" "sleep 5; echo slow"]: tools: command "sh" cancelled: context deadline exceeded
```
The results of `echo fast` and `exit 4` are not available.

**Describe the solution you'd like**
An option that reports the timeout as a value, per command. For example, `cmd.exec_all(cmds, timeout: 2s, on_timeout: "value")` returns `{stdout, stderr, exit_code, timed_out: true}` for the command that timed out and the normal results for the others. The same `timed_out` field could be offered by `cmd.exec`.

**Describe alternatives you've considered**
Wrapping each command with GNU `timeout -k <grace> <limit>`, which turns the timeout into exit code 124 (or 137). It works on Linux only, and there is no direct equivalent on Windows. A per-item timeout (`timeout:` per command) would also solve it.

**Acceptance criteria**
1. With the new option, the example returns three items in input order: `fast` with exit 0, the slow item with `timed_out: true`, and the third with `exit_code` 4.
2. The process tree of the command that timed out is still killed, as today.
3. Without the option, the current behaviour stays.
4. The behaviour is identical on Windows.
