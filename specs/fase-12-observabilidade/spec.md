# Fase 12: Observabilidade

> **Proposta registrada, não aprovada para execução.** Escrita em 2026-12-07. No mesmo dia, o usuário aprovou as decisões D1 a D6, e as tarefas F12-T01 a F12-T04 chegaram a ser feitas. Em seguida, decidiu só registrar a observabilidade e tratá-la depois, de forma geral, talvez com um modelo mais simples. Por isso:
> - o código das F12-T02 a F12-T04 (emissor, batimento e a variável `DRACARYS_EVENTS_RETENTION`) saiu de `src/` e está guardado em [`rascunho/emissor-e-batimento.patch`](rascunho/emissor-e-batimento.patch), que se aplica sobre o commit `8eeae9f`;
> - o contrato saiu de `doc/` e está em [`rascunho/observabilidade.md`](rascunho/observabilidade.md); os trechos retirados do glossário, da `solucao.md`, dos cenários e dos READMEs estão em [`rascunho/trechos-retirados.md`](rascunho/trechos-retirados.md);
> - a sonda (F12-T01) e o que ela descobriu ficam, na [investigação do MHL](../../doc/investigacao-mhl-3.md#observabilidade-f12-t01) e na [solicitação 10](../../doc/solicitacoes-mhl/resolvidas/saida-das-skills-servidas.md), resolvida no MHL 3.3.1.
>
> Ao retomar a fase, revise as decisões antes de qualquer tarefa. Até lá, nenhum agente é instrumentado: os que existem escrevem linhas de log.

## Objetivo
Responder, em uma instância, a três perguntas sem abrir bancos nem ler logs em texto livre:
1. **Quem está fazendo o quê agora?** Quais processos estão vivos, o que cada um tem em mãos, desde quando e em que etapa.
2. **O que foi feito?** A linha do tempo de um caso: da execução que falhou até a issue, a correção, a validação e o pull request, ou da sincronização até a versão disponível.
3. **Algo parou?** Um processo travado ou morto aparece como tal, e a plataforma, Docker ou Windows, sabe disso.

O mesmo formato serve de base para levar os eventos a uma ferramenta externa depois, sem mudar os agentes.

## Situação atual
- **Logs.** O Drogon e a sincronização do Raven escrevem linhas em texto livre com `log.info`, `log.warn` e `log.error` no stdout do serviço. Os identificadores vão no meio do texto, como em `command <id>: attempt 1 failed with TIMEOUT`.
  - Não há campo de agente, de instância nem de caso.
  - Cada processo de execução do Drogon escreve em `DRACARYS_DATA_DIR/logs/worker/<command>.log`.
  - A API usa o log padrão do ASP.NET Core, em texto.
  - O Gendry escreve linhas no mesmo estilo (F08-T06), e as de cada worker vão para `DRACARYS_DATA_DIR/gendry/logs/<n>.log`. O Samwell ainda não existe.
- **Estado.** Os fatos estão nos SQLite de cada agente:
  - Drogon: `command`, `attempt` e `delivery`;
  - Raven: `sync_run`, `notification`, `issue_execution_link` e `pull_request`;
  - Gendry: `issue`, `fix_attempt`, `candidate`, `validation`, `handoff` e `delivery`;
  - Samwell: `cycle`, `cycle_attempt`, `migration_validation`, `publication` e `delivery`.

  Cada agente só lê o próprio banco, e a API só lê o do Drogon. Responder "o que aconteceu com a execução X" exige consultar quatro bancos e o GitHub à mão.
- **Vida dos processos.** Não há batimento. Um processo preso numa chamada, como `git` ou um CLI de IA, só se nota pela falta de linhas no log. O compose não tem `healthcheck`, e o `mhl serve a2a` não tem rota de saúde: `/healthz` dá 405, e só o Agent Card responde.
- **Frota.** As instâncias só compartilham o GitHub. As refs `refs/dracarys/reservations/issue-<n>` (F08) e as de migração (F09) guardam a instância dona e as datas. As labels mostram o estado das issues.
- **O que o MHL 3.2.0 oferece:**
  - `mhl run --format jsonl` emite um evento JSON por linha (`run_start`, `step_start`, `step_end`, `log` e `result`), com `ts`;
  - `log.info(objeto)` escreve o JSON do objeto;
  - os hooks `session_start`, `step_end`, `stop_failure` e `session_end` existem para observar;
  - `context.session_id` identifica a execução;
  - `fs.append` cria e acrescenta.

  O MHL não tem `rename` e não exporta OpenTelemetry. Tem `os.pid()` (sonda F12-T01), e o `mhl serve a2a` 3.2.0 descarta o `log()` das skills; o 3.3.1 passou a escrevê-lo no stdout do servidor ([solicitação 10](../../doc/solicitacoes-mhl/resolvidas/saida-das-skills-servidas.md)).

  **Nota de 2026-12-09 (MHL 3.5.1, adotado).** Desde o MHL 3.4.0, o runtime registra spans de execução, step, chamada de agente, `cmd`/`git`/`http` e extensão, e os entrega à extensão que `MHL_TELEMETRY` nomeia. O pacote oficial `mhl.otel` exporta esses spans por OTLP. Os spans não levam valores de argumento, então não carregam as chaves de correlação do caso. Isso entra na revisão das decisões D1 e D6 quando a fase for retomada ([verificação do MHL 3.5.1](../../doc/investigacao-mhl-3.md#verificação-do-mhl-351-e-do-mhla2a-120-solicitação-9)).

## Decisões (registradas, a revisar)
Aprovadas em 2026-12-07 e devolvidas à proposta no mesmo dia, junto com a fase. Ficam como ponto de partida da revisão.

| ID | Decisão | Escolha registrada | Alternativas consideradas |
|---|---|---|---|
| D1 | Fonte do "o que foi feito" | Cada processo grava eventos estruturados num arquivo JSONL próprio, em `DRACARYS_DATA_DIR/events/`, e repete o evento no stdout. Ninguém lê o SQLite de outro agente. | Só o stdout (o `docker logs` perde os eventos no Windows e na troca do contêiner). Ler os SQLite de todos os agentes (quebra a regra de um banco por agente e acopla os esquemas). |
| D2 | Onde fica a visão | Ferramentas de operação em MHL: `operations/status.mh` e `operations/trace.mh`, rodadas no contêiner ou no host Windows. | Endpoints na API (`GET /v1/activity`), o que amplia o papel da API para além do banco do Drogon. Painel web, fora do escopo desta fase. |
| D3 | Visão da frota | Pelo GitHub, que já é compartilhado: as refs de reserva e de migração, com a instância e as datas, e as labels. Sem infraestrutura nova. | Um coletor central de eventos, o que contraria o "sem infraestrutura nova" da decisão de controle compartilhado. |
| D4 | Retenção | `DRACARYS_EVENTS_RETENTION`, com padrão de `30d`. Um arquivo por processo e por dia, e cada loop apaga os vencidos. | Sem retenção, deixando a limpeza com Operações. |
| D5 | Ordem | Fazer F12-T01 a F12-T04 (sonda, contrato, emissor e batimento) antes da F08-T04, para o Gendry e o Samwell já nascerem instrumentados. O Drogon e o Raven são instrumentados depois (F12-T05). | Fazer a fase inteira depois da Fase 11 e instrumentar o Gendry e o Samwell de novo. **Superada em 2026-12-07:** a fase será tratada depois, de forma geral, e o Gendry e o Samwell não nascem instrumentados. |
| D6 | Ferramentas externas | Fora do escopo. O JSONL com chaves estáveis permite que um coletor (OpenTelemetry Collector, Fluent Bit, CloudWatch Agent) leia os arquivos depois, sem mudar os agentes. | Exportar OpenTelemetry pela API agora, com os agentes MHL de fora. |

## Desenho proposto

```text
processos (API, drogon, worker, raven-sync, raven-a2a-*, gendry, samwell)
   ├─ evento ──► DRACARYS_DATA_DIR/events/<agent>/<process>-<date>.jsonl   (o que foi feito)
   │             + a mesma linha no stdout (docker logs)
   └─ batimento ► DRACARYS_DATA_DIR/status/<agent>-<process>.json          (quem está fazendo o quê)

operations/status.mh  lê status/ (+ refs e labels do GitHub com fleet=true)
operations/trace.mh   lê events/ e monta a linha do tempo de um caso
healthchecks          frescor do status/, Agent Card dos servidores A2A, /healthz da API
```

- **Evento.** Uma linha JSON por fato de domínio, nunca por volta ociosa do loop. Os campos fixos são:
  - `ts`, `level`, `agent`, `instance` (`DRACARYS_INSTANCE_ID`), `process` (o papel, como `drogon`, `worker`, `raven-sync`, `raven-a2a-gendry` ou `gendry`), `session` (`context.session_id`) e `event` (nome estável, como `attempt.finished`);
  - as chaves de correlação conhecidas: `command_id`, `automation_id`, `attempt`, `issue_number`, `notification_id`, `candidate_id`, `pr_number`, `cycle_id` e `ref`;
  - `outcome`, `code` e `message`, um texto curto para pessoas.
- **Caso.** O `command_id` da execução que falhou é a raiz. A issue o leva no corpo (`execution_id`), a validação do Gendry liga o `candidate_id` ao novo `command_id`, e o PR liga a `issue_number`. O `trace.mh` segue esses vínculos.
- **Batimento.** Cada processo de longa duração reescreve o próprio arquivo de status a cada volta, com:
  - `agent`, `instance`, `process`, `session`, `started_at` e `heartbeat_at`;
  - `iteration` e `busy`;
  - `work`, a lista do que tem em mãos, com tipo, id, etapa e início;
  - as versões do `mhl` e do Dracarys.

  Os processos de execução do Drogon e os workers do Gendry escrevem o próprio arquivo e o apagam ao terminar. Um status com `heartbeat_at` mais velho que três intervalos do loop aparece como `stale`.
- **Segredos.** Os eventos levam identificadores, nunca valores de ambiente. As mensagens passam pelo `Shell.summary`, como os logs de hoje. O mascaramento do runtime continua valendo no stdout. Um critério de aceite confere com credenciais-isca.
- **Saúde.**
  - Os loops ficam `unhealthy` no compose quando o status está `stale`.
  - Os servidores A2A respondem pelo Agent Card.
  - A API ganha `GET /healthz`: 200 com o banco do Drogon acessível, 503 sem ele.
  - No Windows, a mesma regra de frescor fica no `operations/status.mh`, porque as tarefas agendadas não têm healthcheck.

## Dependências
- Fases 05 e 07, para instrumentar o Drogon e o Raven.
- Fase 08, para a parte do Gendry, e Fase 09, para a do Samwell. Pela D5, essas fases emitem eventos desde o início.
- Fases 10 e 11, para os healthchecks do compose de produção e o registro no Windows.

## Cenários cobertos
Cenários novos OB-01 a OB-07, escritos em rascunho ([`rascunho/trechos-retirados.md`](rascunho/trechos-retirados.md)). Entram em `doc/cenarios-de-teste.md` quando a fase for aprovada para execução.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F12-E01 | Contrato de eventos: esquema, catálogo por agente, chaves de correlação, status e retenção | `doc/observabilidade.md`, `doc/glossario.md`, seção nova na `doc/solucao.md` |
| F12-E02 | Emissor comum de eventos e de status, com limpeza por retenção | `src/agents/common/events.mh` |
| F12-E03 | Instrumentação do Drogon (loop e processo de execução) e do Raven (sincronização e skills A2A) | `src/agents/drogon/`, `src/agents/raven/` |
| F12-E04 | Instrumentação do Gendry e do Samwell | `src/agents/gendry/`, `src/agents/samwell/` |
| F12-E05 | "Quem está fazendo o quê": visão local e da frota | `src/agents/operations/status.mh` |
| F12-E06 | "O que foi feito": linha do tempo de um caso | `src/agents/operations/trace.mh` |
| F12-E07 | API: log JSON com `command_id`, `GET /healthz` e evento da criação do comando | `src/api/Dracarys.Api/`, `doc/openapi.yaml` |
| F12-E08 | Healthchecks e rotação de logs no compose, e registro no Windows | `src/tests/e2e/compose.test.yml`, compose de produção (Fase 10), instalador Windows (Fase 11) |
| F12-E09 | Testes MHL e cenários E2E | `src/agents/common/tests/events.test.mh`, `src/agents/operations/tests/`, `src/tests/e2e/observability.test.mh` |

## Tarefas
- [x] **F12-T01** Sonda, em `specs/fase-00-testes-iniciais-mhl/sondas/observabilidade/`:
  - escrita atômica do status: arquivo temporário e `mv` pelo `Shell` no Linux, e `Move-Item` no Windows;
  - dois processos com `fs.append` no mesmo arquivo, para decidir entre um arquivo por processo e um por agente;
  - `context.session_id` num `loop workflow` e numa skill servida;
  - custo de um evento por fato com o SQLite em WAL ao lado. (F12-E02)
- [ ] **F12-T02** Escrever o contrato (feito e retirado em 2026-12-07; o rascunho está em `rascunho/`):
  - os campos fixos, o catálogo de eventos de cada agente e as chaves de correlação;
  - o formato do status e a regra do `stale`;
  - a retenção;
  - os nomes novos no glossário, a seção "Observabilidade" na `solucao.md` e os cenários OB-01 a OB-07 em `cenarios-de-teste.md`. (F12-E01)
- [ ] **F12-T03** Escrever `common/events.mh` (feito e retirado em 2026-12-07; o código está no patch de `rascunho/`):
  - `Events.emit(event, fields)` acrescenta a linha ao arquivo do processo e a repete no stdout com o nível;
  - `Status.write(work)` e `Status.clear()`;
  - a limpeza por `DRACARYS_EVENTS_RETENTION`;
  - regras puras testadas, como montar o evento, o nome do arquivo e o vencimento;
  - nenhum valor de ambiente nos campos. (F12-E02)
- [ ] **F12-T04** Ligar o batimento aos loops: cada volta reescreve o status com o trabalho em mãos, e os processos de execução e os workers escrevem o próprio status e o apagam ao fim. (F12-E02, F12-E03) Feito e retirado em 2026-12-07; o código está no patch de `rascunho/`.
- [ ] **F12-T05** Instrumentar o Drogon e o Raven:
  - trocar as linhas de texto livre por eventos do catálogo, com `message` legível;
  - Drogon: reserva, tentativa iniciada e terminada, classificação, issue aberta e entrega;
  - Raven: sincronização e versão disponível, `RegisterIssue`, `OpenPullRequest` e PR aberto. (F12-E03)
- [ ] **F12-T06** Instrumentar o Gendry e o Samwell, de preferência na própria F08 e F09 (D5):
  - Gendry: issue ignorada ou com dados insuficientes, reserva, cada etapa da tentativa, falha da IA, validação, push, PR e Em revisão;
  - Samwell: ciclo, seleção, avaliação, bloqueio e PR. (F12-E04)
- [ ] **F12-T07** Escrever `operations/status.mh`:
  - lê `status/` e lista processo, estado (`active`, `idle` ou `stale`), trabalho, etapa e há quanto tempo;
  - com `--input fleet=true`, lê por `git ls-remote` as refs de reserva e de migração do monorepo e mostra qual instância tem o quê e até quando;
  - saída em texto e em JSON. (F12-E05)
- [ ] **F12-T08** Escrever `operations/trace.mh`:
  - recebe `command`, `issue`, `automation` ou `instance`, e um período opcional;
  - junta os arquivos de eventos e segue os vínculos: execução, issue, validação, PR;
  - imprime a linha do tempo ordenada, com agente, instância e desfecho. (F12-E06)
- [ ] **F12-T09** API:
  - log em JSON no console (`AddJsonConsole`), com o id da requisição e o `command_id`;
  - `GET /healthz`;
  - o evento `command.requested` no mesmo esquema;
  - o OpenAPI atualizado. (F12-E07)
- [ ] **F12-T10** Plataforma:
  - healthchecks no compose de teste e no de produção;
  - rotação do driver de log (`max-size` e `max-file`);
  - `DRACARYS_DATA_DIR/events` e `status` no volume;
  - no instalador Windows, as mesmas pastas e o `status.mh` como verificação;
  - `README.md` e `VARIABLES.md` atualizados. (F12-E08)

## Resultado esperado
Numa instância em funcionamento, Operações roda `mhl run operations/status.mh` e vê, em segundos, cada processo, o que ele tem em mãos e se está vivo. Com `mhl run operations/trace.mh --input command=<id>`, vê a história do caso de ponta a ponta, com agente, instância e desfecho de cada passo, sem consultar bancos nem o GitHub à mão. Um processo travado aparece como `stale` e deixa o serviço `unhealthy`.

## Critérios de aceite
- **F12-CA01 (OB-01, quem está fazendo o quê)**
  - Dado o stack E2E com um comando `controlled-slow` em execução e o `gendry-a` corrigindo a #42,
  - quando Operações roda `status.mh`,
  - então a saída mostra:
    - o processo de execução com o comando, a tentativa 1 e o início;
    - o `gendry-a` com a issue #42 e a etapa atual;
    - a sincronização do Raven ociosa, com a hora da última sincronização.
- **F12-CA02 (OB-02, processo parado)**
  - Dado o loop do Drogon pausado (`docker pause`) por mais de três intervalos,
  - quando Operações roda `status.mh` e o Docker roda o healthcheck,
  - então o Drogon aparece `stale`, e o serviço fica `unhealthy`.
- **F12-CA03 (OB-03, o que foi feito)**
  - Dado o fluxo IN-01 completo,
  - quando Operações roda `trace.mh --input command=<id>`,
  - então a linha do tempo mostra, em ordem e com agente e instância:
    - o pedido na API, a reserva e a tentativa com `ELEMENT_NOT_FOUND`;
    - a classificação, a issue #42 e o `RegisterIssue`;
    - a reserva do Gendry, a IA e a validação da candidata, com o seu `command_id`;
    - o push, o `OpenPullRequest`, o PR #100 e a issue Em revisão.
- **F12-CA04 (OB-04, sem segredos)**
  - Dadas credenciais-isca em todas as variáveis `*_TOKEN` e `*_API_KEY`,
  - quando os cenários CA01 a CA03 rodam,
  - então nenhum arquivo de `events/` e `status/`, nem o stdout dos serviços, contém o valor de uma isca.
- **F12-CA05 (OB-05, frota)**
  - Dada a #47 reservada por `fixer-a` e o `fixer-b` em outra instância,
  - quando Operações roda `status.mh --input fleet=true` na instância do `fixer-b`,
  - então vê a reserva da #47 com `fixer-a`, a última renovação e o vencimento.
- **F12-CA06 (OB-06, retenção)**
  - Dados arquivos de eventos com datas anteriores à retenção,
  - quando um loop dá a volta seguinte,
  - então os arquivos vencidos somem e os do dia continuam.
- **F12-CA07 (OB-07, saúde da API)**
  - Dada a API com o banco do Drogon acessível e depois sem ele,
  - quando o healthcheck chama `GET /healthz`,
  - então responde 200 e depois 503, sem expor caminho nem configuração.
- **F12-CA08**
  - Dado `mhl run --format jsonl` ou o stdout de qualquer serviço,
  - quando um evento é emitido,
  - então a linha é JSON válido com os campos fixos do contrato, e `jq` filtra por `command_id`.

## Verificação
```sh
mhl lint src/agents && mhl test src/agents
dotnet test src/Dracarys.slnx
docker compose -f src/tests/e2e/compose.test.yml up -d --build
mhl test src/tests/e2e/observability.test.mh
```

## Fora do escopo e pendências
- Painel web, métricas agregadas e alertas. Os eventos e o status são a base para uma fase futura.
- Exportação para OpenTelemetry, Loki ou CloudWatch (D6).
- A homologação no Windows (Fase 11) e em EC2.
