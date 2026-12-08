<!-- Repository: mh-language/mhl-core-runtime · Template: Bug report -->
# mhl serve a2a: log() output of a served skill is discarded

**Describe the bug**
With mhl 3.2.0, whatever a skill served by `mhl serve a2a` writes with `log()` or `log.*` appears nowhere: not on the server's stdout, not on its stderr. Only the server's startup line is printed. The same `log()` in `mhl run` prints to stdout, and `mhl run --format jsonl` delivers it as a `log` event.

We run several `mhl serve a2a` servers in containers. Each skill writes one structured line per domain fact and relies on stdout so that `docker logs` and the container's log driver show what the server did. With the output discarded, a server that registers issues and opens pull requests shows only its startup line, and a failing skill leaves its reason only in the A2A response.

**To Reproduce**
```mh
// skills/Echo.mh
type EchoInput = { label: string }
type EchoOutput = { label: string }

/// Writes one line with log(), one with log.info() and one appended to /dev/stdout.
workflow Echo(req: EchoInput): EchoOutput {
    output: {
        label: req.label
    }

    step Answer {
        log("via-log ${req.label}")
        log.info("via-log-info ${req.label}")
        fs.append("/dev/stdout", "via-dev-stdout ${req.label}\n")
    }
}
```
```sh
MHL_SERVE_TOKEN=tok-probe-123 mhl serve a2a --addr 127.0.0.1:18799 skills > serve.out 2> serve.err &
curl -s -X POST http://127.0.0.1:18799/ -H "Authorization: Bearer tok-probe-123" -H 'Content-Type: application/json' \
  -d '{"jsonrpc":"2.0","id":"1","method":"message/send","params":{"configuration":{"blocking":true},"message":{"role":"user","messageId":"m1","parts":[{"kind":"text","text":"Echo"}],"metadata":{"skill":"Echo","input":{"label":"one"}}}}}'
kill %1; cat serve.out serve.err
```

Observed (macOS arm64, and the same in a linux/amd64 container through `docker logs`):
```text
# the task ends with "state":"completed"
# server stdout
mhl serve a2a: 1 skill(s) from skills on http://127.0.0.1:18799/
via-dev-stdout one
# server stderr: empty
```
`via-log one` and `via-log-info one` are missing. Only the line appended to `/dev/stdout` with `fs.append` reaches the server's stdout.

**Expected behavior**
1. `log()` and `log.*` of a served skill reach the server's output, as in `mhl run` (`log`/`log.info` on stdout, `log.warn`/`log.error` on stderr, or a single stream, as long as the docs say which).
2. Each line identifies its task, for example with the skill name and the A2A task id as a prefix, or as JSONL like `mhl run --format jsonl`, selected by a `serve` option, so that the lines of two concurrent tasks can be told apart.
3. Secret redaction applies to those lines as it does in `mhl run`.
4. The same for `mhl serve mcp`, if its tools' output is discarded too.

**Acceptance criteria**
1. With the `Echo` skill above, after one call, the server's stdout contains `via-log one` and `via-log-info one`, besides the startup line.
2. Two concurrent calls with different labels produce lines that identify each task.
3. A value read with `env("PROBE_TOKEN", sensitive: true)` and written with `log()` comes out as `[REDACTED]` in the server's output.
4. The `mhl serve a2a` docs (the `mhl-serving` skill) say where a skill's output goes.

**Environment**
- mhl 3.2.0 (`mhl version`), macOS arm64 and linux/amd64 (Docker).

**Workaround**
On Linux and macOS, appending to `/dev/stdout` with `fs.append` reaches the server's stdout, without the runtime's redaction. There is no equivalent on Windows.
