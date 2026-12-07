# Sonda do pacote `mhl.a2a` 1.0.0

Sustenta a [solicitação 8](../../../../doc/solicitacoes-mhl/resolvidas/cliente-a2a.md). O ambiente da rodada de 2026-12-06:
- MHL 3.1.0 em macOS arm64;
- `mhl.a2a` 1.0.0, instalado com `mhl extension install mhl.a2a`, que é o pacote de `packages-v1.1.0`. O lock está em `client/extensions.lock`.

## Como rodar

Use uma pasta de rascunho fora do repositório:

```sh
cp -R client server server-wait /tmp/a2a-probe/ && cd /tmp/a2a-probe/client
mhl extension install mhl.a2a
export MHL_BUNDLED_EXTENSIONS=        # só o pacote do projeto
(cd ../server && MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18799 . &)
env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS= PROBE_URL=http://127.0.0.1:18799/ PROBE_TOKEN=probe-token-123456 mhl run probe.mh --env-file /dev/null
env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS= PROBE_URL=http://127.0.0.1:18799/ mhl run wrongtoken.mh --env-file /dev/null
```

Para `blocking.mh` e `errshape.mh`, sirva `server-wait/`, que tem uma skill só e nenhuma entrada obrigatória.

## Saída observada

- **`probe.mh`, contra `server/`:** `Register` é uma skill com entradas obrigatórias, e o Agent Card diz "Pass inputs as message.metadata.input".
  ```text
  1 text send error: Raven.send: a2a: call "message/send" to agent "Raven" failed: invalid inputs for "Register": missing required input "issue_number", "notification_id" (declared: "issue_number", "notification_id") (code -32602)
  2 json text send error: … o mesmo -32602: o texto JSON não vira entrada …
  3 get_task error: Raven.get_task: a2a: call "tasks/get" to agent "Raven" failed: task "00000000-0000-0000-0000-000000000000" not found (code -32001)
  4 card skills: ["Register"]
  ```
- **`wrongtoken.mh`:**
  ```text
  5 wrong token error: Raven.send: a2a: call "message/send" to agent "Raven" failed: HTTP 401 Unauthorized (code 401)
  ```
- **Duas skills no mesmo servidor (`Register` e `Wait`):** qualquer `send`, mesmo `send("Wait")`, falha assim:
  ```text
  Raven.send: a2a: call "message/send" to agent "Raven" failed: message.metadata.skill is required; skills: Register, Wait (code -32602)
  ```
- **`blocking.mh`, contra `server-wait/`:** a skill `Wait` leva 3 s.
  ```text
  6 send returned after 3s: state=completed text={ "label": "x", "status": "done" }
  ```
- **`errshape.mh`:** o valor capturado por `catch (e)` é texto.
  ```text
  is_string=true is_object=false
  code=null message=null
  ```

No código do pacote:
- `src/ops.go`, `send`: a mensagem tem só `messageId`, `role` e uma parte de texto, sem `metadata`, e vai com `configuration.blocking: true`;
- `src/client.go`, `sendAndWait`: consulta `tasks/get` até um estado final ou até o `poll_timeout`;
- `a2aError`: guarda `Code`, mas o MHL só recebe o texto de `Error()`.
