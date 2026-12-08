# Sonda da observabilidade (F12-T01)

Sustenta o contrato de eventos e de status da [Fase 12](../../../fase-12-observabilidade/spec.md) e o emissor `src/agents/common/events.mh`. O resultado está em [`doc/investigacao-mhl-3.md`](../../../../doc/investigacao-mhl-3.md#observabilidade-f12-t01). A rodada é de 2026-12-07, com o MHL 3.2.0:
- no macOS arm64 (APFS);
- no Linux, na imagem `dracarys/dracarys:test` (`linux/amd64`, emulada pelo Rosetta no Docker Desktop), com os arquivos num volume nomeado (ext4), como o `DRACARYS_DATA_DIR` do compose.

As perguntas:
1. **Status atômico.** Uma reescrita do arquivo de status com `fs.write` deixa um leitor ver o arquivo vazio ou pela metade? O arquivo temporário seguido de `mv` pelo processo filho resolve? Quanto custa?
2. **`fs.append` concorrente.** Dois ou quatro processos `mhl` acrescentando linhas ao mesmo arquivo ao mesmo tempo intercalam ou rasgam linhas? A resposta decide entre um arquivo por processo e um arquivo por papel.
3. **`context.session_id`.** É o mesmo em todas as voltas de um `loop workflow`? Uma tool o lê? E numa skill servida por `mhl serve a2a`?
4. **Custo.** Quanto um evento por fato acrescenta a uma escrita no SQLite em WAL?

## Programas

| Pasta | Programa | Papel |
|---|---|---|
| `status/` | `writer.mh` | Reescreve o status `count` vezes: `mode=direct` (`fs.write` no próprio arquivo), `atomic` (`fs.write` num `.tmp` ao lado e `mv -f`) ou `atomic-windows` (o mesmo com `pwsh` `Move-Item -Force`, **escrito e não verificado**, fica para a Fase 11). |
| | `reader.mh` | Lê o arquivo `rounds × reads` vezes, o mais rápido que pode, e conta as leituras `ok`, `empty`, `torn` (texto que não é JSON) e `missing`. |
| | `run.sh` | Roda um escritor e um leitor ao mesmo tempo. |
| `append/` | `appender.mh` | Acrescenta `count` linhas JSON de `size` bytes com `fs.append`, uma chamada por linha, com o escritor, a sequência e o `os.pid()`. |
| | `check.mh` | Confere cada linha (JSON válido), a contagem e a ordem por escritor e quantas vezes o escritor muda de uma linha para a seguinte. |
| | `run.sh` | Roda 2 ou 4 escritores ao mesmo tempo no mesmo arquivo e depois a conferência. |
| `session/` | `loop.mh` | `loop workflow` de 3 voltas que imprime `context.session_id` no hook `session_start`, no step e dentro de uma tool, com `os.pid()`. |
| | `a2a/Whoami.mh`, `call.sh` | Skill que devolve o `context.session_id` e o `os.pid()` da chamada; `call.sh` a chama duas vezes por `message/send` bloqueante. |
| `cost/` | `cost.mh` | `count` inserções num SQLite em WAL (`mode=db`), com um evento de ~400 bytes acrescentado ao arquivo por inserção (`event`) e também repetido no stdout com `log()` (`event+stdout`). |

## Como rodar

Use uma pasta de rascunho fora do repositório (`$W`). O `cost.mh` precisa do bundle da extensão SQLite.

```sh
W=$(mktemp -d)

# 1. status: direto e atômico, com leitor concorrente; depois o custo de cada modo, sozinho
sh status/run.sh $W direct 9000 2048 9000 10
sh status/run.sh $W atomic 3000 2048 9000 10
for m in direct atomic; do
  /usr/bin/time -p mhl run status/writer.mh --env-file /dev/null --state-dir $W/st-$m \
    --input file=$W/alone-$m.json --input mode=$m --input count=2000 --input size=2048
done

# 2. append concorrente: 2 escritores com linhas de 300 B, 4 KiB e 64 KiB; 4 escritores; linhas de 1 MiB
for s in 300 4096 65536; do sh append/run.sh $W 5000 $s 2; done
sh append/run.sh $W 2500 300 4
sh append/run.sh $W 200 1048576 2

# 3. sessão no loop e numa skill servida
mhl run session/loop.mh --env-file /dev/null --state-dir $W/st-loop
MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18799 session/a2a > $W/serve.log 2>&1 &
sleep 2; sh session/call.sh 18799 probe-token-123456; cat $W/serve.log; kill %1

# 4. custo, com o bundle da extensão
export MHL_BUNDLED_EXTENSIONS="$HOME/.cache/dracarys/extensoes"
for m in db event event+stdout; do
  rm -f $W/cost.db* $W/cost.jsonl
  /usr/bin/time -p env PROBE_DB=$W/cost.db mhl run cost/cost.mh --env-file /dev/null --state-dir $W/st-cost \
    --input file=$W/cost.jsonl --input mode=$m --input count=2000
done
```

No Linux, a mesma sequência roda dentro da imagem, com a sonda montada só para leitura e os arquivos num volume nomeado:

```sh
docker volume create obs-probe
docker run --rm --platform linux/amd64 --user 0 --entrypoint sh -v obs-probe:/data dracarys/dracarys:test -c 'chmod 777 /data'
docker run --rm --platform linux/amd64 --entrypoint bash -v "$PWD":/probe:ro -v obs-probe:/data dracarys/dracarys:test -c '
  mkdir -p /data/w
  for s in 300 4096 65536; do sh /probe/append/run.sh /data/w 5000 $s 2; done
  sh /probe/append/run.sh /data/w 2500 300 4
  sh /probe/append/run.sh /data/w 200 1048576 2
  sh /probe/status/run.sh /data/w direct 9000 2048 9000 10
  sh /probe/status/run.sh /data/w atomic 3000 2048 9000 10'
```

(A imagem não tem `/usr/bin/time`; ali os tempos vêm de `date +%s.%N` antes e depois.)

## Saída observada

### 1. Status atômico

```text
# macOS
writer direct: 9000 rewrites of 2048 bytes
reader: {"empty":5243,"missing":0,"ok":84757,"torn":0}
(numa rodada anterior, mais longa: {"empty":7505,"missing":0,"ok":82493,"torn":2})
writer atomic: 3000 rewrites of 2048 bytes
reader: {"empty":0,"missing":0,"ok":90000,"torn":0}
writer direct: 2000 rewrites → real 0.11      writer atomic: 2000 rewrites → real 3.34   (≈ 1,6 ms por reescrita)

# Linux (volume ext4, amd64 emulado)
reader: {"empty":2596,"missing":0,"ok":87403,"torn":1}      ← direct
reader: {"empty":0,"missing":0,"ok":90000,"torn":0}         ← atomic
writer direct: 2000 rewrites → real 0.22      writer atomic: 2000 rewrites → real 24.46  (≈ 12 ms por reescrita, emulado)
```

- O `fs.write` trunca e depois escreve (`os.WriteFile`): um leitor concorrente vê o arquivo vazio em 3% a 8% das leituras feitas durante as reescritas e, raramente, só o começo do texto.
- O arquivo temporário seguido de `mv -f` (o `rename(2)`, atômico no mesmo sistema de arquivos) não deixou nenhuma leitura vazia, rasgada ou ausente em 90000 leituras, nos dois sistemas.
- O custo é o de um processo filho: cerca de 1,6 ms no macOS e 12 ms no Linux emulado pelo Rosetta (num Linux nativo, a ordem é a do macOS). Uma reescrita por volta do loop é desprezível diante da espera de 2 s do Drogon e do `RAVEN_INTERVAL`.
- **Windows (não verificado).** O `writer.mh` traz a variante `atomic-windows`, com `pwsh -NoProfile -NonInteractive -Command "Move-Item -LiteralPath $args[0] -Destination $args[1] -Force"`. A atomicidade da troca no NTFS e o comportamento com um leitor que tenha o arquivo aberto (o `Move-Item` pode falhar com acesso negado) ficam para a homologação da Fase 11. O emissor trata uma troca que falha como um batimento perdido, sem derrubar o processo.

### 2. `fs.append` concorrente

```text
# macOS
2 escritores × 5000 linhas de 300 B:   {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":9216}
2 × 5000 de 4 KiB:                     {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":9611}
2 × 5000 de 64 KiB:                    {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":9384}
4 × 2500 de 300 B:                     {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":9989}
4 × 2500 de 8 KiB:                     {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":9964}
2 × 200 de 1 MiB:                      {"lines":400,"torn":0,"out_of_order":0,"writer_switches":399}

# Linux (volume ext4, amd64 emulado)
2 × 5000 de 300 B:                     {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":5888}
2 × 5000 de 4 KiB:                     {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":7388}
2 × 5000 de 64 KiB:                    {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":7959}
4 × 2500 de 300 B:                     {"lines":10000,"torn":0,"out_of_order":0,"writer_switches":8751}
2 × 200 de 1 MiB:                      {"lines":400,"torn":0,"out_of_order":0,"writer_switches":277}
```

- Os escritores se alternam quase linha a linha (`writer_switches` perto do número de linhas), e nenhuma linha saiu rasgada ou misturada, de 300 B a 1 MiB, com 2 e 4 processos, nos dois sistemas. Cada escritor tem todas as suas linhas, em ordem.
- O fonte do runtime confirma o mecanismo: o `fs.append` abre o arquivo com `O_APPEND` e grava o texto inteiro numa única chamada `write` (`internal/features/nativeops/fs.go`).
- **Windows (não verificado).** O Go abre com `FILE_APPEND_DATA` no Windows; a mesma conferência fica para a Fase 11.

### 3. `context.session_id`

```text
hook session_start: session=eaf4db3dd7cbe9d89cab7717229dbaa3 pid=47061
iteration 1: context=eaf4db3d… tool=eaf4db3d… started_at=2026-12-07T16:00:22Z pid=47061
iteration 2: context=eaf4db3d… tool=eaf4db3d… started_at=2026-12-07T16:00:22Z pid=47061
iteration 3: context=eaf4db3d… tool=eaf4db3d… started_at=2026-12-07T16:00:22Z pid=47061

# skill Whoami, duas chamadas ao mesmo servidor
"data":{"label":"first","pid":47063,"session":"11e2319f16bae53e40aa6ec00b429d79"}
"data":{"label":"second","pid":47063,"session":"16441728c88f8cc4f4c632867ed59c8b"}

# serve.log: só a linha de partida
mhl serve a2a: 1 skill(s) from session/a2a on http://127.0.0.1:18799/
```

- No `loop workflow`, o `context.session_id` e o `context.started_at` são os mesmos em todas as voltas, no hook e dentro de uma tool chamada pelo step. Identificam o processo do loop.
- Numa skill servida, cada chamada tem a própria sessão, e o `os.pid()` é o do servidor.
- `os.pid()` existe no 3.2.0 (o spec da Fase 12 dizia que não havia identificador do processo).
- **Achado: o `log()` de uma skill servida não chega ao stdout nem ao stderr do `mhl serve a2a`.** O servidor roda cada tarefa com o `Out` do `execsvc` nulo, que descarta a saída (`internal/a2aserver/server.go`, `runTask`). O eco do evento no stdout, previsto na D1, não acontece nos servidores `raven-a2a-*`; o arquivo de eventos continua valendo.
- Achados laterais:
  - sob `mhl test`, `context` não existe: uma tool que lê `context.session_id` fora de uma execução falha com `undefined variable "context"`;
  - um `memory` `kv` com `store: "memory"` não passa de uma chamada servida para a seguinte (cada tarefa começa do zero), mas dura o processo inteiro num `mhl run`, voltas do loop incluídas;
  - o `fs.append` e o `fs.write` não mascaram segredos: um valor lido com `env(…, sensitive: true)` sai `[REDACTED]` no stdout e em claro no arquivo.

### 4. Custo de um evento por fato

```text
# macOS, 2000 fatos (duas rodadas)
cost db:            real 0.14 / 0.12
cost event:         real 0.23 / 0.22     event bytes 831786 (≈ 416 B por evento)
cost event+stdout:  real 0.23 / 0.23

# Linux (volume ext4, amd64 emulado)
cost db:            real 0.90 / 1.13
cost event:         real 1.33 / 1.46
cost event+stdout:  real 1.64 / 1.15
```

- Um evento custa cerca de 0,05 ms no macOS e 0,2 ms no Linux emulado, a mesma ordem de uma inserção no SQLite em WAL, e muito menos que qualquer fato de domínio (um processo, um `git`, uma chamada HTTP).
- Um evento típico tem ~400 B: 10 eventos por comando e 10 mil comandos por dia dão ~40 MB por dia, e ~1,2 GB com a retenção padrão de 30 dias.

### 5. Saída das skills servidas e o contorno por `/dev/stdout`

Acrescentada depois da rodada F12-T01, para a [solicitação 10](../../../../doc/solicitacoes-mhl/resolvidas/saida-das-skills-servidas.md), resolvida no MHL 3.3.1. A skill `a2a-stdout/skills/Echo.mh` escreve uma linha com `log()`, uma com `log.info()` e uma com `fs.append("/dev/stdout", …)`.

```sh
# macOS arm64
cd a2a-stdout
MHL_SERVE_TOKEN=tok-probe-123 mhl serve a2a --addr 127.0.0.1:18799 skills > serve.out 2> serve.err &
sh call.sh 18799 tok-probe-123 one        # "state":"completed"
kill %1; cat serve.out serve.err

# Linux, na imagem de teste (o diretório montado só para leitura)
docker run --rm -d --name a2a-stdout-probe --platform linux/amd64 -v "$PWD/skills:/skills:ro" \
  -e MHL_SERVE_TOKEN=tok-probe-123 -p 127.0.0.1:18798:8710 --entrypoint mhl dracarys/dracarys:test serve a2a --addr :8710 /skills
sh call.sh 18798 tok-probe-123 linux; docker logs a2a-stdout-probe; docker rm -f a2a-stdout-probe
```

Saída observada (2026-12-07, MHL 3.2.0):
```text
# macOS: stdout do servidor; stderr vazio
mhl serve a2a: 1 skill(s) from skills on http://127.0.0.1:18799/
via-dev-stdout one

# Linux: docker logs
mhl serve a2a: 1 skill(s) from /skills on http://[::]:8710/
via-dev-stdout linux
```
- As linhas de `log()` e de `log.info()` não aparecem em lugar nenhum: nem no stdout, nem no stderr do servidor.
- A linha acrescentada a `/dev/stdout` aparece no stdout do servidor e no `docker logs`. O Windows não tem `/dev/stdout`.

#### Com o MHL 3.3.1 (2026-12-07)

A skill `a2a-stdout/skills-3.3.1/Echo.mh` acrescenta duas linhas à `Echo`: um valor lido com `env("PROBE_TOKEN", sensitive: true)`, para o critério 3, e um `log.warn()`. O binário 3.3.1 ficou numa pasta de rascunho, fora do `~/.mhl/bin/mhl`.

```sh
# macOS arm64: uma chamada e depois duas simultâneas
cd a2a-stdout
MHL_SERVE_TOKEN=tok-probe-123 PROBE_TOKEN=probe-secret-value-123 mhl serve a2a --addr 127.0.0.1:18799 skills-3.3.1 > serve.out 2> serve.err &
sh call.sh 18799 tok-probe-123 one
sh call.sh 18799 tok-probe-123 alpha & sh call.sh 18799 tok-probe-123 beta & wait
kill %1; cat serve.out serve.err; grep -c probe-secret-value-123 serve.out serve.err

# Linux: o binário linux-amd64 da release montado na imagem de teste
docker run --rm -d --name a2a-probe-331 --platform linux/amd64 -v "$PWD/skills-3.3.1:/skills:ro" -v "<pasta do binário>:/opt/mhl331:ro" \
  -e MHL_SERVE_TOKEN=tok-probe-123 -e PROBE_TOKEN=probe-secret-value-123 -p 127.0.0.1:18797:8710 \
  --entrypoint /opt/mhl331/mhl dracarys/dracarys:test serve a2a --addr :8710 /skills
sh call.sh 18797 tok-probe-123 linux; docker logs a2a-probe-331; docker rm -f a2a-probe-331
```

Saída observada (as três tarefas terminam `completed`):
```text
# macOS: stdout do servidor; stderr vazio; o segredo aparece 0 vez nos dois
mhl serve a2a: 1 skill(s) from skills on http://127.0.0.1:18799/
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] session: 7b8ff86a5ffb94c1cc693f57edfecc4b
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] step: Answer
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] via-log one
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] [INFO] via-log-info one
via-dev-stdout one
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] secret [REDACTED] one
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] [WARN] via-log-warn one
[Echo task=9d5c7d097a66285b4b684da1c2b79fc5] via-log alpha
[Echo task=dd07b302ca057fe592e5620337ffdc22] via-log beta
…  (as demais linhas de alpha e beta, cada uma com o prefixo da sua tarefa)

# Linux: docker logs
mhl serve a2a: 1 skill(s) from /skills on http://[::]:8710/
[Echo task=472a3b9ad378d76b5a888f14de71a7e2] via-log linux
[Echo task=472a3b9ad378d76b5a888f14de71a7e2] [INFO] via-log-info linux
via-dev-stdout linux
[Echo task=472a3b9ad378d76b5a888f14de71a7e2] secret [REDACTED] linux
[Echo task=472a3b9ad378d76b5a888f14de71a7e2] [WARN] via-log-warn linux
```
- `log()`, `log.*` e as linhas `session:` e `step:` saem no stdout do servidor, com a skill e o id da tarefa A2A como prefixo. O `log.warn()` também sai no stdout.
- O valor sensível sai `[REDACTED]`.
- A linha acrescentada a `/dev/stdout` continua saindo, sem prefixo.
