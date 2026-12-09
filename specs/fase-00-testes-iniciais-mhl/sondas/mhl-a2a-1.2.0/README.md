# Sonda do prazo das requisições do `mhl.a2a` 1.2.0

Sustenta a baixa da [solicitação 9](../../../../doc/solicitacoes-mhl/resolvidas/timeout-do-cliente-a2a.md). Repete a [sonda do 1.1.0](../mhl-a2a-1.1.0/) com os seis critérios de aceite. O ambiente da rodada de 2026-12-09:
- MHL 3.5.1 em macOS arm64, o binário de `~/.mhl/bin/mhl`, igual ao do `mhl-3.5.1-darwin-arm64.tar.gz` da release `v3.5.1`;
- `mhl.a2a` 1.2.0, da release `packages-v1.4.0`, instalado por id. O 3.5.1 lista essa release, então o pacote entra sem `--allow-unofficial`. O lock está em `client/extensions.lock`.

## Como rodar

Use uma pasta de rascunho fora do repositório e portas livres. As portas abaixo não colidem com as dos testes do projeto: a 18798, por exemplo, é a do `raven/a2a-gendry` nos testes do Gendry. O `hang.mh` leva 60 s e o `long.mh` leva 70 s, então rode tudo junto. Cada `nc -l` aceita uma única conexão, por isso cada declaração que fala com um servidor mudo tem a própria porta.

```sh
cp -R client server /tmp/a2a-1.2.0/ && cd /tmp/a2a-1.2.0/client
mhl extension install mhl.a2a
mhl lint typo.mh                                      # critério 4

for p in 18851 18852 18856 18857 18858; do (sleep 150 | nc -l 127.0.0.1 $p >/dev/null &); done
(cd ../server && MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18855 . &)

base=(env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS= PROBE_TOKEN=probe-token-123456)
$base HANG_URL=http://127.0.0.1:18851/ mhl run hang.mh --env-file /dev/null &
$base HANG_URL=http://127.0.0.1:18852/ PROBE_TIMEOUT=2s mhl run property.mh --env-file /dev/null &
$base HANG_URL=http://127.0.0.1:18857/ SLOWER_URL=http://127.0.0.1:18858/ mhl run literal.mh --env-file /dev/null &
$base PROBE_URL=http://127.0.0.1:18855/ mhl run long.mh --env-file /dev/null &
$base HANG_URL=http://127.0.0.1:18856/ PROBE_TIMEOUT=2s mhl run mask.mh --env-file /dev/null &
$base PROBE_URL=http://127.0.0.1:18853/ mhl run url.mh --env-file /dev/null   # nada escuta na 18853
$base PROBE_URL=http://127.0.0.1:18853/ mhl run urlnomark.mh --env-file /dev/null
$base mhl run urlblank.mh --env-file /dev/null
$base PROBE_URL="   " mhl run urlblank.mh --env-file /dev/null
$base PROBE_URL=http://127.0.0.1:18853/ mhl run typo.mh --env-file /dev/null
wait
```

Os papéis dos programas:
- `property.mh` e `literal.mh` cobrem o critério 1. O primeiro lê o `timeout:` do ambiente e o segundo usa um literal. O `literal.mh` também confere o `timeout:` por chamada, que substitui o da declaração (comportamento esperado 2).
- `hang.mh` cobre o critério 2: a declaração não tem `timeout:`.
- `long.mh` cobre o critério 3: um `send` com espera, `timeout: 2s` e `poll_timeout: 300s`, para `server/Slow.mh`, uma skill de 70 s.
- `typo.mh` cobre o critério 4, com `poll_timout:`, no lint e na execução.
- `url.mh` cobre o critério 5: a URL é lida com `sensitive: false` e o token com `sensitive: true`. O `urlnomark.mh` lê a URL sem `sensitive: false`, como a letra do critério pedia.
- `urlblank.mh` cobre o critério 6, com `PROBE_URL` ausente e em branco.
- `mask.mh` registra um achado lateral: um prazo lido com `env()` sem `sensitive: false`.

## Saída observada

As linhas `session:` e `step:` foram omitidas. Cada `mhl run` com o pacote imprime também, uma vez, o aviso `extension "mhl.a2a": manifest declares OS-level permissions (network/filesystem/subprocess) that the mhl host does not enforce — the extension runs with this process's privileges; isolate untrusted extensions with a container or an unprivileged user`.

```text
# critério 1: property.mh (PROBE_TIMEOUT=2s) e literal.mh
1 env property: after 2s kind=error reason=transport code=0 message=a2a: call "message/send" to agent "Hang" failed: request failed: Post "http://127.0.0.1:18852/": context deadline exceeded
1 literal: after 2s kind=error reason=transport code=0
1 per call: after 3s kind=error reason=transport code=0 message=a2a: call "message/send" to agent "Slower" failed: request failed: Post "http://127.0.0.1:18858/": context deadline exceeded
                                         (declaração com timeout: 30s, chamada com timeout: 3s)
# critério 2: hang.mh, sem a propriedade
2 no property: after 60s kind=error reason=transport code=0

# critério 3: long.mh
3 long skill: after 70s kind=task state=completed data={"status":"done"} reason=null code=null

# critério 4: mhl lint typo.mh (sai com 1) e mhl run typo.mh (sai com 1, antes de qualquer requisição)
typo.mh:4: error: a2a "Typo": unknown property "poll_timout" — the a2a extension declares only url, headers, timeout, poll_interval, poll_timeout
mhl: runtime: step "Call" failed: typo.mh:9:9: a2a "Typo": unknown property "poll_timout" — the a2a extension declares only url, headers, timeout, poll_interval, poll_timeout

# critério 5: url.mh
5 error: a2a: call "message/send" to agent "Plain" failed: request failed: Post "http://127.0.0.1:18853/": dial tcp 127.0.0.1:18853: connect: connection refused
5 later text: calling http://127.0.0.1:18853/ again
5 token echo: [REDACTED]
# critério 5, pela letra: urlnomark.mh, url: env("PROBE_URL") sem sensitive: false
5b error: a2a: call "message/send" to agent "Plain" failed: request failed: Post "[REDACTED]": dial tcp 127.0.0.1:18853: connect: connection refused
5b later text: calling [REDACTED] again

# critério 6: urlblank.mh, sai com 1 nos dois casos, sem requisição
mhl: runtime: step "Calls" failed: urlblank.mh:8:9: Plain.send: auth: environment variable "PROBE_URL" is missing or empty
mhl: runtime: step "Calls" failed: urlblank.mh:8:9: Plain.send: auth: environment variable "PROBE_URL" is blank (whitespace only)

# achado lateral: mask.mh, timeout: env("PROBE_TIMEOUT") sem sensitive: false
mask: after [REDACTED] kind=error reason=transport
mask: the text [REDACTED] and the word [REDACTED]econds
```

- O prazo vale para cada requisição. Com um prazo, o `send` com espera pede `blocking: false` e acompanha a tarefa por `tasks/get` até o `poll_timeout`, então uma skill de 70 s completa com `timeout: 2s`.
- Uma propriedade que o pacote não declara é erro no lint e na execução. É a regra do MHL 3.3.0 para toda extensão.
- O critério 5 foi atendido pela marcação explícita do MHL 3.3.0, e não pela regra que a solicitação pedia: sem `sensitive: false`, a URL continua mascarada, embora o pacote não declare a `url` como sensível.
- Com `sensitive: false`, a URL continua obrigatória: ausente ou em branco, a chamada é recusada antes de qualquer requisição. A URL também fica legível no erro e no texto escrito depois. O token, lido com `sensitive: true` no `headers:`, continua `[REDACTED]`.
- **Achado lateral.** Sem `sensitive: false`, um `env()` numa propriedade de extensão é mascarado mesmo que não seja segredo. Um valor curto, como o `2s` de um prazo, então some de toda saída seguinte, inclusive dentro de outras palavras. Na troca do `common/a2a.mh` (F07-T12), a URL e o prazo vão com `sensitive: false`.
