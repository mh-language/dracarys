<!-- Repository: mh-language/mhl-core-runtime · Template: Feature request -->
# mhl.a2a: send to typed skills (metadata), send without waiting, and expose the error code

**Is your feature request related to a problem? Please describe.**
We use `mhl serve a2a` to expose typed workflows as A2A skills, with one server per caller. Other mhl programs need to call those skills. The official client, `mhl.a2a` 1.0.0 (from `packages-v1.1.0`, on mhl 3.1.0), cannot make these calls. Today we keep our own JSON-RPC client over `http.post`. There are three gaps:

1. **No way to call a typed skill.** `send(message, context?)` sends a single text part. `mhl serve a2a` selects the skill from `message.metadata.skill` and reads the inputs from `message.metadata.input`; its own Agent Card says "Pass inputs as message.metadata.input". With a skill that has required inputs, `send` gets -32602. With two skills on one server, every `send` gets `message.metadata.skill is required`.
2. **`send` always waits for the task.** It sets `configuration.blocking: true` and polls `tasks/get` until a terminal state or `poll_timeout` (120 s by default). There is no way to get the task id and return. Our senders are durable state machines: they store the task id right after `message/send` and poll it on later iterations of a long-running loop, so the loop never blocks and a delivery survives a restart on either side.
3. **The error code only exists as text.** A failure is raised, and `catch (e)` binds a string such as `a2a: call "tasks/get" to agent "Raven" failed: task "…" not found (code -32001)`. Our senders act on the code: 401 holds the delivery, -32602 is a final refusal, -32001 means the server lost the task and we resend with the same id, and 0 (transport) backs off. The package already has `a2aError.Code`, but it never reaches the program.

**To Reproduce**
```mh
// server/Register.mh — MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18799 .
workflow Register {
    input notification_id: string
    input issue_number: number
    var answer = {status: ""}
    step Answer {
        time.sleep(3s)
        answer = {status: "registered", issue: issue_number}
    }
    output: answer
}
```
```mh
// client/probe.mh — with `mhl extension install mhl.a2a`
extension a2a Raven {
    url: env("PROBE_URL")
    headers: { "Authorization": "Bearer " + env("PROBE_TOKEN", sensitive: true) }
}
workflow Probe {
    step TextSend {
        try { log("${Raven.send("Register")}") } catch (e) { log("send error: ${e}") }
    }
    step UnknownTask {
        try { Raven.get_task("00000000-0000-0000-0000-000000000000") } catch (e) { log("is_string=${is_string(e)} code=${e?.code}") }
    }
}
```

**Observed**
```text
send error: Raven.send: a2a: call "message/send" to agent "Raven" failed: invalid inputs for "Register": missing required input "issue_number", "notification_id" (declared: "issue_number", "notification_id") (code -32602)
is_string=true code=null
```
- With two skills on the server, every call fails: `message.metadata.skill is required; skills: Register, Wait (code -32602)`.
- Against a single skill with no required input that takes 3 s, `send` returns after 3 s with `state=completed`.
- A wrong token gives `failed: HTTP 401 Unauthorized (code 401)`, again only as text.

**Describe the solution you'd like**
1. **Metadata on `send`.** `send` accepts message metadata, or a skill and an input directly, and sends them in `message.metadata`. For example, `Raven.send("RegisterIssue", metadata: {skill: "RegisterIssue", input: {…}})` or `Raven.send(skill: "RegisterIssue", input: {…})`.
2. **Send without waiting.** A `send` option such as `wait: false`, or a `submit(...)` method, returns the task (`task_id`, `state`) right after `message/send`, with no polling. The caller follows up with the existing `get_task(id)`.
3. **Error code as data.** The program can read the failure's code without parsing text. Either an option that returns the failure as a value, such as `{kind: "error", method, code, http_status, message}`, or an exception value with `code` and `method` fields. The code is the JSON-RPC code, the HTTP status, or 0 for a transport failure, as `a2aError.Code` is today.

**Acceptance criteria**
1. Against `mhl serve a2a` with the skills `Register` (required inputs) and `Wait`, a `send` with skill `Register` and input `{notification_id: "n-1", issue_number: 42}` completes with the typed output `{status: "registered", issue: 42}`.
2. Against `Wait`, which takes 3 s, the no-wait send returns in under 1 s with a `task_id` and state `submitted` or `working`. `get_task(task_id)` after 3 s returns `completed` with the output.
3. For `get_task` of an unknown task, a wrong token and an unreachable server, the program reads -32001, 401 and 0 without parsing text.
4. Today's text-only, waiting `send` is unchanged, and the header token stays redacted in all output.

**Environment**
- mhl 3.1.0, macOS arm64; `mhl.a2a` 1.0.0 (`packages-v1.1.0`).

**Workaround**
A client in mhl that posts JSON-RPC with `http.post` (`message/send` with `metadata.skill` and `metadata.input`, then `tasks/get`) and classifies the HTTP status and JSON-RPC error codes itself.
