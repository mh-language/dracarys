# Sonda do prazo das requisições do `mhl.a2a` 1.1.0

Sustenta a [solicitação 9](../../../../doc/solicitacoes-mhl/resolvidas/timeout-do-cliente-a2a.md). O ambiente da rodada de 2026-12-07:
- MHL 3.2.0 em macOS arm64;
- `mhl.a2a` 1.1.0, da release `packages-v1.2.0`, instalado pela URL e com `--allow-unofficial`, porque o 3.2.0 ainda lista a `packages-v1.1.1`. O lock está em `client/extensions.lock`.

## Como rodar

Use uma pasta de rascunho fora do repositório. Cada programa leva pelo menos 60 s, então rode os três juntos:

```sh
cp -R client server server-wait /tmp/a2a-timeout/ && cd /tmp/a2a-timeout/client
mhl extension install \
  "https://github.com/mh-language/mhl-core-runtime/releases/download/packages-v1.2.0/mhl-a2a.tar.gz#sha256=052e0b8a73b6ef6b6ecea0ed9717cddedd5692c305d3dbccdf0a052ce761bcfe" \
  --allow-unofficial

sleep 200 | nc -l 127.0.0.1 18796 >/dev/null &   # aceita a conexão e nunca responde
sleep 200 | nc -l 127.0.0.1 18794 >/dev/null &
(cd ../server && MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18795 . &)

base=(env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS= PROBE_TOKEN=probe-token-123456)
$base HANG_URL=http://127.0.0.1:18796/ mhl run hang.mh --env-file /dev/null &
$base PROBE_URL=http://127.0.0.1:18795/ mhl run long.mh --env-file /dev/null &
$base HANG_URL=http://127.0.0.1:18794/ PROBE_TIMEOUT=2s mhl run property.mh --env-file /dev/null &
wait
```

Os papéis dos programas:
- `hang.mh` faz um envio sem espera a um servidor que aceita a conexão e não responde, e mede quanto tempo a chamada leva para desistir.
- `long.mh` faz um envio com espera e `poll_timeout: 300s` para `server/Slow.mh`, uma skill que leva 70 s.
- `property.mh` repete o `hang.mh` com uma propriedade `timeout:` de 2 s, lida do ambiente, que o pacote não declara. `mhl lint` não acusa a propriedade.

## Saída observada

```text
1 hang: after 60s kind=error reason=transport code=0 message=a2a: call "message/send" to agent "Hang" failed: request failed: Post "[REDACTED]": context deadline exceeded
2 long skill: after 71s kind=task state=completed data={"status":"done"} reason=null code=null message=null
3 timeout property: after 60s kind=error reason=transport
```

- O prazo de cada requisição é de 60 s, e a declaração não o muda.
- O prazo vale por requisição: a skill de 70 s completa, porque o servidor responde ao `message/send` logo e o cliente acompanha a tarefa por `tasks/get`.
- A URL sai como `[REDACTED]` porque um `env()` numa propriedade de extensão é sempre mascarado.

## Token no `headers:` da declaração

O `mhl.a2a` lê o token no `headers:` da declaração `extension a2a`, e não dentro de uma `tool`, como pede a regra de credenciais do `AGENTS.md`. Esta parte confere os riscos que a regra evita: checkpoint, argv, log e ambiente de processo filho.

```sh
TOK=canary-ZX81QW-token
(cd ../server-wait && MHL_SERVE_TOKEN=$TOK mhl serve a2a --addr 127.0.0.1:18797 . &)
base=(env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS= PROBE_URL=http://127.0.0.1:18797/ PROBE_TOKEN=$TOK)

# checkpoint: o resultado do send e o Agent Card ficam em var, e o passo seguinte falha
$base mhl run ckpt.mh --env-file /dev/null --state-dir /tmp/a2a-ckpt
grep -rc "ZX81\|Bearer\|Authorization" /tmp/a2a-ckpt/.mhl/state

# ambiente do processo da extensão, durante a chamada de 3 s, com uma credencial-isca no mhl
$base DROGON_GITHUB_TOKEN=canary-GH77-token HTTPS_PROXY= mhl run plain.mh --env-file /dev/null &
sleep 1.5; ps -E -ww -p "$(pgrep -f extensions/mhl.a2a/bin | head -1)" -o command=
```

Saída observada:
- **Checkpoint.** `Ckpt.json` guarda `result` (artefatos, `data`, `task_id` e `status`) e `card` (o Agent Card), sem o token e sem `Bearer` ou `Authorization`. Uma declaração não vai para o checkpoint.
- **Log.** O `log` do token mostra `[REDACTED]`, e o erro de chamada mostra a URL como `Post "[REDACTED]"`. O token não aparece na saída nem no erro.
- **Processo da extensão.** Roda só com `HTTPS_PROXY`, `MHL_EXTENSION_API` e `MHL_EXTENSION_ID`. Nem a isca `DROGON_GITHUB_TOKEN`, presente no processo `mhl`, nem o token chegam ao ambiente dele. O runtime passa só as variáveis que o manifesto lista em `permissions.environment` (`launchEnv`, em `manifest.go`), e o token segue pelo protocolo, na entrada padrão, sem passar por argv.

## URL lida do ambiente

Numa propriedade de extensão, um `env()` sem valor padrão é tratado como credencial: é recusado quando falta e tem o valor mascarado. Os programas rodam sem servidor, contra uma porta onde nada escuta:

```sh
base=(env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS=)
$base PROBE_URL=http://127.0.0.1:18793/ mhl run urlmask.mh --env-file /dev/null
$base PROBE_URL=http://127.0.0.1:18793/ mhl run urlplain.mh --env-file /dev/null
$base mhl run urlblank.mh --env-file /dev/null
```

Saída observada:
```text
# urlmask.mh: url: env("PROBE_URL"), sem padrão
masked: a2a: call "message/send" to agent "Masked" failed: request failed: Post "[REDACTED]": dial tcp 127.0.0.1:18793: connect: connection refused
masked later text: calling [REDACTED] again
# urlplain.mh: url: env("PROBE_URL", default: "")
default: a2a: call "message/send" to agent "Plain" failed: request failed: Post "http://127.0.0.1:18793/": dial tcp 127.0.0.1:18793: connect: connection refused
later text: calling http://127.0.0.1:18793/ again
# urlblank.mh: o mesmo, com PROBE_URL ausente
mhl: runtime: step "Calls" failed: urlblank.mh:8:9: Plain.send: a2a: call "message/send" to agent "Plain" failed: no url configured
```

- No `urlmask.mh`, a declaração `Plain`, com padrão, também mostra `[REDACTED]`, porque a `Masked` já tinha marcado o mesmo valor. Por isso o `urlplain.mh` roda à parte.
- Com a URL ausente, a falha é lançada mesmo com `on_error: "result"`: é um erro de configuração, e não de rede.
