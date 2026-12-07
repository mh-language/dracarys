<!-- Repository: mh-language/mhl-core-runtime · Template: Feature request -->
# mhl.a2a: a configurable deadline for each request, and a readable url

**Is your feature request related to a problem? Please describe.**
`mhl.a2a` 1.1.0 (from `packages-v1.2.0`, on mhl 3.2.0) covers everything we need to call typed skills served by `mhl serve a2a`: `skill:`/`input:`, `wait: false` and `on_error: "result"`. One gap is left. Every HTTP request the package makes has a fixed 60 s deadline (`defaultTimeout` in `client.go`), and the declaration has no property to change it.

Our senders run inside long-running loop workflows. The deadline of each HTTP call comes from the environment (for example `DROGON_HTTP_TIMEOUT=30s`), both for `http.*` calls and for `message/send` and `tasks/get`. With the package:
- a receiver that accepts the connection and never answers holds the loop for 60 s per call, whatever the configured value;
- tests that simulate a stuck receiver with a short deadline wait 60 s per call;
- a `timeout:` property on the declaration is dropped silently: the package reads only `url`, `headers`, `poll_interval` and `poll_timeout` (`configFrom` in `ops.go`), and `mhl lint` reports nothing.

A second, smaller gap is the url. The receiver's url comes from the environment too. In an extension property, an `env()` call without a default is treated as a credential whatever the property is: it fails closed when unset or blank, and its value is redacted. With `url: env("RAVEN_URL")`, every failure reads `Post "[REDACTED]"`, and any later output that contains the url, even text the program writes, is redacted as well. `url: env("RAVEN_URL", default: "")` keeps it readable but drops the fail-closed check (an unset variable then fails the call with `no url configured`). So a program has to choose between fail-closed and a readable url, although the url is not a secret. The package already declares which properties are sensitive (`headers: object sensitive ["Authorization", "Proxy-Authorization", "Cookie"]` in `extension.mh`), and `url` is not one of them.

**To Reproduce**
```sh
sleep 200 | nc -l 127.0.0.1 18796 >/dev/null &   # accepts the connection, never answers
```
```mh
// PROBE_TIMEOUT=2s, with mhl.a2a 1.1.0 installed in the project
extension a2a Hang {
    url: env("HANG_URL")
    headers: { "Authorization": "Bearer " + env("PROBE_TOKEN", sensitive: true) }
    timeout: env("PROBE_TIMEOUT")
}
workflow PropertyProbe {
    step NoWait {
        var before = time.now()
        var r = Hang.send(skill: "Wait", wait: false, on_error: "result")
        log("after ${time.diff(time.now(), before)}s kind=${r.kind} reason=${r?.reason}")
    }
}
```

**Observed**
```text
# without the timeout property
after 60s kind=error reason=transport code=0 message=a2a: call "message/send" to agent "Hang" failed: request failed: Post "[REDACTED]": context deadline exceeded

# with timeout: env("PROBE_TIMEOUT"), PROBE_TIMEOUT=2s; mhl lint → No problems found.
after 60s kind=error reason=transport

# wait: true and poll_timeout: 300s, against a mhl serve a2a skill that takes 70 s
after 71s kind=task state=completed data={"status":"done"}

# url: env("PROBE_URL"), no default, nothing listening
Post "[REDACTED]": dial tcp 127.0.0.1:18793: connect: connection refused
calling [REDACTED] again            (the program wrote "calling http://127.0.0.1:18793/ again")

# url: env("PROBE_URL", default: "")
Post "http://127.0.0.1:18793/": dial tcp 127.0.0.1:18793: connect: connection refused
calling http://127.0.0.1:18793/ again
```
The deadline applies to each request, not to the whole wait: a waiting `send` reaches the end of a 70 s skill because the server answers `message/send` at once and the client follows the task with `tasks/get` until `poll_timeout`.

**Describe the solution you'd like**
1. **A deadline on the declaration.** A property such as `timeout:` sets the deadline of each HTTP request the package makes: the Agent Card, `message/send`, `tasks/get` and `tasks/cancel`. It takes a literal (`timeout: 10s`) or a string from `env()` (`timeout: env("DROGON_HTTP_TIMEOUT")`), as `poll_timeout` and the `timeout:` of `http.*` already do. Without it, the deadline stays 60 s.
2. **Optionally, a per-call deadline.** A `timeout:` by name on each operation that overrides the declaration's.
3. **Unknown properties.** A property the package does not declare, such as `timeout:` today or a typo such as `poll_timout:`, is reported by `mhl lint` or at run time instead of being dropped.
4. **A readable url.** `env()` in a property the package does not declare sensitive, such as `url`, still fails closed when unset or blank, but is not redacted. Sensitive properties, such as the credential headers, keep today's behaviour.

**Acceptance criteria**
1. With `timeout: env("PROBE_TIMEOUT")` and `PROBE_TIMEOUT=2s`, a no-wait send to a server that accepts the connection and never answers returns, with `on_error: "result"`, `kind=error`, `reason=transport` and `code=0` in under 3 s. The same holds for the literal `timeout: 2s`.
2. Without the property, the same call still takes 60 s.
3. With `timeout: 2s` and `poll_timeout: 300s`, a waiting `send` to a `mhl serve a2a` skill that takes 70 s completes with `state=completed`: the deadline applies to each request, not to the wait.
4. `mhl lint` reports a property the package does not declare, such as `poll_timout: 5s`.
5. With `url: env("PROBE_URL")` and no default, a failed call shows the url in its message, and later text that contains the url is printed whole. The token read in `headers:` stays `[REDACTED]`.
6. With `url: env("PROBE_URL")` and `PROBE_URL` unset or blank, the call is still refused before any request.

**Environment**
- mhl 3.2.0, macOS arm64; `mhl.a2a` 1.1.0 (`packages-v1.2.0`, installed with `--allow-unofficial`, since 3.2.0 still lists `packages-v1.1.1`).

**Workaround**
A client in mhl that posts JSON-RPC with `http.post`, whose `timeout:` reads a string from the environment. For the url, `env("…", default: "")` plus our own startup validation.
