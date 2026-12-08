# Solicitação: as linhas de `log` de uma skill servida por `mhl serve a2a` devem sair na saída do servidor

**Situação.** Resolvida no MHL 3.3.1 (2026-12-07). Os critérios 1 a 4 foram conferidos no macOS e no Linux ([verificação](../../investigacao-mhl-3.md#verificação-do-mhl-331-solicitação-10)). Ela foi aberta no mesmo dia, sem bloqueio, porque nasceu da Fase 12 (observabilidade), que voltou a ser proposta. Quando a fase for retomada, o eco dos eventos no stdout dos servidores `raven-a2a-*` usa o próprio `log()`, sem contorno.

**Versão testada.**
- MHL 3.2.0 (`mhl version`), no macOS arm64 e no Linux (imagem `dracarys/dracarys:test`, `linux/amd64`).
- Sondas: [`specs/fase-00-testes-iniciais-mhl/sondas/observabilidade/`](../../../specs/fase-00-testes-iniciais-mhl/sondas/observabilidade/), seções 3 (`context.session_id`) e 5 (saída das skills servidas).

**Impacto no projeto.** Cada processo do Dracarys deve deixar no stdout o que fez, para que o `docker logs` e o driver de log do contêiner o mostrem. A observabilidade proposta na Fase 12 repete ali um evento estruturado por fato ([rascunho do contrato](../../../specs/fase-12-observabilidade/rascunho/observabilidade.md)). O Three-Eyed Raven recebe as notificações dos outros agentes em três servidores `mhl serve a2a`, um por remetente. As skills `RegisterIssue` e `OpenPullRequest` registram issues e abrem pull requests. Elas são o ponto em que uma falha do Drogon vira PR.

No `mhl serve a2a` 3.2.0, o que uma skill escreve com `log()` ou `log.*` não aparece em lugar nenhum: nem no stdout, nem no stderr do servidor. Por isso:
- o `docker logs raven-a2a-gendry` mostra só a linha de partida do servidor, mesmo depois de vários pedidos de PR;
- uma skill que falha deixa a razão só na resposta ao remetente e no SQLite do Raven;
- um critério como o da Fase 12, de que toda linha de evento aparece também no stdout do serviço, não valeria para esses servidores.

**Passos para reproduzir.**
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

**Comportamento observado.**
```text
# a tarefa termina com "state":"completed"
# stdout do servidor
mhl serve a2a: 1 skill(s) from skills on http://127.0.0.1:18799/
via-dev-stdout one
# stderr do servidor: vazio
```
- As linhas `via-log one` e `via-log-info one` somem. O mesmo acontece no Linux, no `docker logs`.
- Só a linha que a skill acrescenta a `/dev/stdout` com `fs.append` chega ao stdout do servidor.
- O mesmo `log()` num `mhl run` sai no stdout, e `mhl run --format jsonl` o entrega como evento `log`.

**Comportamento esperado.**
1. O que uma skill escreve com `log()` e `log.*` sai na saída do servidor, como num `mhl run`: `log()` e `log.info()` no stdout, e `log.warn()` e `log.error()` no stderr, ou todos num só fluxo, desde que a documentação diga qual.
2. Cada linha identifica a tarefa, por exemplo com a skill e o id da tarefa A2A como prefixo, ou num formato JSONL equivalente ao do `mhl run --format jsonl`, escolhido por uma opção do `serve`. Assim, as linhas de duas tarefas simultâneas podem ser separadas.
3. O mascaramento de segredos vale para essas linhas, como vale no `mhl run`.
4. O mesmo vale para o `mhl serve mcp`, se ele também descarta a saída das ferramentas.

**Critérios de aceite.**
1. Com a skill `Echo` acima, depois de uma chamada, o stdout do servidor contém `via-log one` e `via-log-info one`, além da linha de partida.
2. Duas chamadas simultâneas, com rótulos diferentes, produzem linhas que identificam a tarefa de cada uma.
3. Um valor lido com `env("PROBE_TOKEN", sensitive: true)` e escrito com `log()` sai `[REDACTED]` na saída do servidor.
4. A documentação do `mhl serve a2a` (skill `mhl-serving`) diz para onde vai a saída das skills.

**Contorno.** No Linux e no macOS, a skill pode acrescentar a linha a `/dev/stdout` com `fs.append`, e ela chega ao stdout do servidor e ao `docker logs`. Esse caminho não tem o mascaramento do runtime: o emissor proposto na Fase 12 mascarava as credenciais por conta própria antes de gravar ([rascunho](../../../specs/fase-12-observabilidade/rascunho/)). O Windows não tem `/dev/stdout`, mas lá o Raven roda como tarefa agendada, sem console, e os eventos ficam no arquivo. O uso do contorno depende de decisão do usuário (ver "Bloqueios e decisões" do [`progresso.md`](../../../specs/progresso.md)).

Com os critérios atendidos no 3.3.1, o contorno não é mais necessário: o emissor, quando a Fase 12 for retomada, usa `log()` também nas skills servidas.
