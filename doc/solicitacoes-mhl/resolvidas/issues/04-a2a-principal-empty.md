<!-- Repository: mh-language/mhl-core-runtime · Suggested label: bug -->
# `mhl serve a2a`: `context.principal` is always empty, even with `--principal-header`

**Version.** mhl 3.0.0 (darwin-arm64). The same was observed on 2.3.0.

**Summary.** `mhl serve a2a --token … --principal-header X-Caller` accepts the flag, but the served workflow always sees `context.principal == ""`. `handleRPC` in `src/mhl-runtime/internal/a2aserver/server.go` calls `if _, ok := s.guard.check(w, r); !ok` and discards the principal that `guard.check` (`security.go`) extracts from the header. The MCP transport does pass it on (`mcpserver/server.go`, `Principal: sess.getPrincipal()`).

**Steps to reproduce.** `served/record.mh`:
```mh
type Request = { id: string }
type Reply = { principal: string }

workflow Record(req: Request): Reply {
    step S {
        log("principal=[${context.principal}]")
    }

    output: { principal: context.principal }
}
```
```sh
MHL_SERVE_TOKEN=t mhl serve a2a --addr 127.0.0.1:18710 --principal-header X-Caller served &
curl -s -H 'Authorization: Bearer t' -H 'X-Caller: drogon' -H 'Content-Type: application/json' \
  -d '{"jsonrpc":"2.0","id":"1","method":"message/send","params":{"configuration":{"blocking":true},"message":{"role":"user","messageId":"m1","parts":[{"kind":"text","text":"x"}],"metadata":{"skill":"Record","input":{"id":"n1"}}}}}' \
  http://127.0.0.1:18710/
```

**Observed.** The task completes, and `result.artifacts[0].parts[0].text` is `{"principal": ""}`, both for `X-Caller: drogon` and for `X-Caller: gendry`. Setting the header name through `MHL_SERVE_PRINCIPAL_HEADER` gives the same result. Authentication itself works: without the token the call gets HTTP 401.

**Expected.** With `--token` and `--principal-header`, the served workflow receives the header value of the authenticated call in `context.principal`, as the MCP transport does.

**Impact.** We need one A2A service that accepts different operations from different callers. For example, only one caller may ask for a pull request. Without the caller identity, we run one `mhl serve a2a` per caller, each with its own token and only that caller's skill. That means three processes and three ports where one would do.

**Acceptance criteria.**
1. An authenticated call with `X-Caller: drogon` yields `context.principal == "drogon"`.
2. Calls with `X-Caller: drogon` and `X-Caller: gendry` can be told apart in the workflow.
3. Without `--principal-header`, or without the header in the call, `context.principal` stays `""`.
4. A call without a token, or with a wrong one, is still refused with HTTP 401, with or without the principal header.
