# Trechos retirados da documentação oficial

Em 2026-12-07 a Fase 12 voltou a ser proposta (ver o [spec](../spec.md)). Os trechos abaixo saíram da documentação oficial e dos READMEs nesse dia e ficam aqui só como referência, para quando a observabilidade for retomada. O contrato inteiro está em [`observabilidade.md`](observabilidade.md), nesta pasta, e o código retirado está em [`emissor-e-batimento.patch`](emissor-e-batimento.patch).

Os links dos trechos foram ajustados para esta pasta.

# `doc/solucao.md`: seção "Observabilidade" (antes de "Cenários de teste")

## Observabilidade

Cada processo do Dracarys grava um evento estruturado por fato de domínio, uma linha JSON num arquivo por agente, papel e dia em `DRACARYS_DATA_DIR/events/`, e repete a linha no stdout. Os processos de longa duração reescrevem a cada volta um arquivo de status em `DRACARYS_DATA_DIR/status/`, com o trabalho em mãos e o prazo a partir do qual ficam `stale`. Ninguém lê o banco de outro agente: as ferramentas de operação leem esses arquivos, e a frota se vê pelas refs e labels do GitHub. A retenção dos eventos é `DRACARYS_EVENTS_RETENTION`, de 30 dias por padrão. O formato, o catálogo de eventos de cada agente, as chaves de correlação, a regra do `stale` e as limitações conhecidas estão em [Observabilidade](observabilidade.md); as decisões, no [spec da Fase 12](../spec.md).

# `doc/cenarios-de-teste.md`: seção "Observabilidade" (antes de "Critérios ainda em definição")

## Observabilidade

Os eventos e o status seguem o contrato de [Observabilidade](observabilidade.md). Os cenários rodam no stack E2E (`src/tests/e2e/compose.test.yml`).

```gherkin
# language: pt
Funcionalidade: Acompanhar os processos e a história de um caso

  Cenário: OB-01 Ver quem está fazendo o quê
    Dado o stack E2E com um comando controlled-slow em execução
    E o gendry-a corrigindo a issue #42
    Quando Operações roda operations/status.mh
    Então a saída mostra o processo de execução com o comando, a tentativa 1 e o início
    E mostra o gendry-a com a issue #42 e a etapa atual
    E mostra a sincronização do Three-Eyed Raven ociosa, com a hora da última sincronização

  Cenário: OB-02 Identificar um processo parado
    Dado o loop do Drogon pausado com docker pause por mais de três intervalos
    Quando Operações roda operations/status.mh e o Docker roda o healthcheck
    Então o Drogon aparece como stale
    E o serviço drogon fica unhealthy

  Cenário: OB-03 Reconstituir o que foi feito num caso
    Dado o fluxo IN-01 completo
    Quando Operações roda operations/trace.mh com o command_id da execução que falhou
    Então a linha do tempo mostra, em ordem e com o agente e a instância de cada passo:
      | passo                                                                   |
      | o pedido na API, a reserva e a tentativa com ELEMENT_NOT_FOUND          |
      | a classificação, a issue #42 e o RegisterIssue                          |
      | a reserva do Gendry, a IA e a validação da candidata, com o seu command_id |
      | o push, o OpenPullRequest, o PR #100 e a issue Em revisão               |

  Cenário: OB-04 Manter os segredos fora dos eventos e do status
    Dadas credenciais-isca em todas as variáveis *_TOKEN e *_API_KEY
    Quando os cenários OB-01 a OB-03 rodam
    Então nenhum arquivo de events/ e de status/ contém o valor de uma isca
    E o stdout dos serviços também não contém

  Cenário: OB-05 Ver as reservas da frota
    Dada a issue #47 reservada pelo fixer-a
    E o fixer-b rodando em outra instância
    Quando Operações roda operations/status.mh com fleet=true na instância do fixer-b
    Então vê a reserva da #47 com o fixer-a, a última renovação e o vencimento

  Cenário: OB-06 Apagar os eventos vencidos
    Dados arquivos de eventos com datas anteriores a DRACARYS_EVENTS_RETENTION
    Quando um loop dá a volta seguinte
    Então os arquivos vencidos somem
    E os arquivos do dia continuam

  Cenário: OB-07 Informar a saúde da API
    Dada a API com o banco do Drogon acessível
    Quando o healthcheck chama GET /healthz
    Então a API responde 200
    E, sem o banco do Drogon, responde 503
    E nenhuma das respostas expõe caminho nem configuração
```

# `doc/glossario.md`: seção "Nomes acrescentados na Fase 12" (no fim do arquivo)

## Nomes acrescentados na Fase 12

Nomes criados a partir de 2026-12-07 pela observabilidade (F12-T01 a F12-T04). O contrato completo, com o catálogo de eventos, está em [`observabilidade.md`](observabilidade.md).

### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `DRACARYS_EVENTS_RETENTION` | variável comum a todos os agentes | Retenção dos arquivos de eventos: `<n>d`, com `n` de 1 a 99999 dias; padrão `30d` (D4). Cada loop apaga os vencidos de todos os agentes. |
| `DRACARYS_DATA_DIR/events/<agent>/<process>-<YYYY-MM-DD>.jsonl` | diretório de dados | Arquivo de eventos de um agente, papel e dia UTC, compartilhado pelos processos do mesmo papel (sonda F12-T01). |
| `DRACARYS_DATA_DIR/status/<agent>-<process>.json`, `status/<agent>-<process>-<key>.json`; `<arquivo>.tmp` | diretório de dados | Status de um processo de longa duração, ou de um processo curto com várias cópias (`key`), reescrito por `.tmp` + `mv`. |
| `ts`, `level`, `agent`, `instance`, `process`, `session`, `event` | campos fixos de todo evento | Instante UTC, nível (`info`, `warn`, `error`), agente, `DRACARYS_INSTANCE_ID`, papel do processo, `context.session_id` e nome do fato. |
| `command_id`, `automation_id`, `attempt`, `issue_number`, `notification_id`, `candidate_id`, `pr_number`, `cycle_id`, `ref` | chaves de correlação dos eventos | Os identificadores que ligam os fatos de um caso. |
| `outcome`, `code`, `message` | campos de desfecho dos eventos | Desfecho numa palavra, código de falha ou de classe e texto curto (`Shell.summary`). |
| `stage`, `operation`, `sender`, `branch`, `version`, `failure_class`, `exit_code`, `reserved_until`, `check`, `count` | campos de domínio dos eventos | Os únicos campos aceitos além dos fixos, de correlação e de desfecho. |
| `drogon`, `raven`, `gendry`, `samwell`, `api` | valores de `agent` | Os agentes que emitem eventos; a API entra com `command.requested`. |
| `drogon`, `worker`, `raven-sync`, `raven-a2a-drogon`, `raven-a2a-gendry`, `raven-a2a-samwell`, `gendry`, `samwell`, `api` | valores de `process` | Os papéis dos processos. `worker` é o processo de execução do Drogon e o processo por issue do Gendry. |
| `process.started`, `iteration.failed`, `events.expired`; `delivery.recorded`, `delivery.changed` | eventos comuns | Dos loops; dos remetentes de notificações. |
| `command.orphaned`, `catalog.loaded`, `catalog.problem`, `catalog.refused`, `command.reserved`, `command.released`, `command.classified`, `issue.opened`, `issue.failed` | eventos do loop do Drogon | Ver o catálogo. |
| `version.pinned`, `build.finished`, `attempt.started`, `attempt.finished`, `command.finished`, `command.released`, `command.discarded` | eventos do processo de execução do Drogon | Ver o catálogo. |
| `sync.interrupted`, `sync.attempt_failed`, `sync.finished`, `version.available` | eventos da sincronização do Raven | Ver o catálogo. |
| `notification.received`, `notification.refused`, `notification.retry`, `issue.registered`, `pull_request.opened`, `pull_request.revalidate` | eventos das skills A2A do Raven | Ver o catálogo. |
| `issue.ignored`, `issue.insufficient_data`, `issue.skipped`, `reservation.claimed`, `reservation.lost`, `reservation.released`, `fix.attempt_started`, `fix.stage`, `fix.ai_finished`, `candidate.created`, `validation.requested`, `validation.finished`, `branch.pushed`, `fix.failure`, `fix.attempt_finished`, `issue.in_review`, `issue.fix_failed` | eventos do Gendry | Ver o catálogo. |
| `cycle.skipped`, `cycle.reserved`, `cycle.no_candidate`, `migration.stage`, `assessment.finished`, `verification.finished`, `migration.blocked`, `branch.pushed`, `cycle.closed` | eventos do Samwell | Ver o catálogo. |
| `command.requested` | evento da API | Comando gravado ou devolvido pela `Idempotency-Key` (`outcome` `created` ou `replayed`). |
| `agent`, `instance`, `process`, `key`, `session`, `pid`, `started_at`, `heartbeat_at`, `interval_seconds`, `stale_after`, `iteration`, `busy`, `work`, `details`, `versions` (`mhl`, `dracarys`) | campos do status | O batimento de um processo. `versions.dracarys` vale `unknown` até o manifesto da Fase 10. |
| `work[]`: `kind` (`command`, `sync`, `issue`, `cycle`), `id`, `stage`, `since`, `attempt` | itens do status | O que o processo tem em mãos; `since` se mantém entre as escritas enquanto o mesmo item segue em mãos. |
| `starting`, `version`, `build`, `attempt`; `running`; `sync` | valores de `stage` no status | Etapas do processo de execução do Drogon; comando em execução no loop do Drogon; sincronização do Raven. |
| `active`, `idle`, `stale` | estado de um status (`Status.state`) | `stale` depois de `stale_after`; senão `active` com trabalho em mãos, ou `idle`. |
| `[REDACTED]` | texto dos eventos e do status | Troca, feita pelo emissor, do valor de uma credencial de `CommonVariables.credential_names()` presente no ambiente, porque o runtime não mascara arquivos (sonda F12-T01). |
| `catalog_commit`, `recovered`, `started`, `classified`, `issues`, `notified`, `delivered`, `cleaned`, `failed` | `details` do status do loop do Drogon | Os contadores da última volta (`IterationReport`) e se ela falhou. |
| `last_sync_run`, `last_sync_at`, `last_sync_status`, `last_sync_commit`, `last_sync_failed_operation` | `details` do status da sincronização do Raven | A última execução terminada (`sync_run`). |

### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `Events` | `src/agents/common/events.mh` | Emissor de eventos: `start(source)`, `start_test(source, data_dir)` (só testes), `stop()`, `emit`/`warn`/`error(event, fields)`, `cleanup()`, e as regras puras `build`, `problems`, `file_name`, `is_expired`, `retention_days` e `redact`. |
| `Status` | `src/agents/common/events.mh` | Batimento: `write(report)`, `clear()`, `remove(data_dir, agent, process, key)`, `read(path)`, e as regras puras `build`, `state`, `after` e `file_name`. |
| `EventSource` | tipo em `events.mh` | A identidade do processo: `agent`, `process`, `key?`, `interval_seconds?`. |
| `WorkItem`, `StatusReport` | tipos em `events.mh` | Um item em mãos; um batimento (`work`, `iteration?`, `busy?`, `details?`, `stale_after?`). |
| `EventIdentity` | `memory` `kv` em `events.mh` | A identidade, o diretório de dados dos testes, o último `work` e a versão do `mhl`, na memória do processo. |
| `DrogonLoop.heartbeat`, `DrogonLoop.details`, `DrogonLoop.work_item`, `DrogonLoop.interval_seconds` | `src/agents/drogon/drogon.mh` | O status do loop do Drogon. |
| `Execution.observe`, `Execution.beat` | `src/agents/drogon/lib/execution.mh` | A identidade e o status do processo de execução do Drogon. |
| `SyncLoop.heartbeat`, `SyncLoop.busy_seconds`, `SyncLoop.interval_seconds`, `SyncRuns.last_details` | `src/agents/raven/lib/sync-tools.mh` | O status da sincronização do Raven. |

### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `EventsTest` | `src/agents/common/tests/events.test.mh` | Apoio dos testes do emissor. |
| `EventsEmit`, `EventsFixture` | `src/agents/tests/fixtures/events-emit.mh` | Processo que emite eventos e escreve status com credenciais-isca, para os testes de processo do emissor. |

# `src/agents/VARIABLES.md`

Na tabela das variáveis comuns, depois de `DRACARYS_DATA_DIR`, cuja descrição terminava em "work, candidates, events and status files":

| `DRACARYS_EVENTS_RETENTION` | no | Retention of the event files in `DRACARYS_DATA_DIR/events/`: `<n>d`, with `n` an integer from 1 to 99999. Each loop deletes the files of every agent whose date is older than that (`doc/observabilidade.md`). Use the same value in every service. | days | `30d` | `90d` | no |

# `src/agents/README.md`

Na tabela do `common/`, depois de `common/ai.mh`:

| `common/events.mh` | Observability of the processes (`doc/observabilidade.md`): `Events.start(source)` declares the agent and role of the process, `Events.emit`/`warn`/`error` append one JSON line to `DRACARYS_DATA_DIR/events/<agent>/<process>-<date>.jsonl` and repeat it on stdout, `Status.write(report)` rewrites `status/<agent>-<process>[-<key>].json` atomically (`.tmp` + `mv`), `Status.clear()` deletes it, and `Events.cleanup()` deletes the expired event files (`DRACARYS_EVENTS_RETENTION`); credentials present in the environment become `[REDACTED]` in the files |

# `src/agents/drogon/README.md`

Parágrafo depois da descrição do loop:

Heartbeat (`common/events.mh`, `doc/observabilidade.md`): the loop rewrites `<DRACARYS_DATA_DIR>/status/drogon-drogon.json` at startup and after each iteration, with the running commands and the counters of the iteration, and deletes the expired event files of every agent. Each execution process writes `status/drogon-worker-<command>.json` at each stage and deletes it when it ends; the loop deletes the file of a process that died, with its work folder.

# `src/agents/raven/README.md`

Frase no fim do parágrafo do loop de sincronização:

The loop rewrites `<DRACARYS_DATA_DIR>/status/raven-raven-sync.json` at startup, before each sync (busy) and after it (idle, with the last run), and deletes the expired event files of every agent (`common/events.mh`, `doc/observabilidade.md`).

# `src/agents/gendry/tests/validate.test.mh`

As listas de variáveis do teste de validação traziam `"DRACARYS_EVENTS_RETENTION",` (nomes declarados) e `"DRACARYS_EVENTS_RETENTION=30d",` (padrões).
