# Observabilidade do Dracarys

> **Rascunho.** Este contrato saiu de `doc/` em 2026-12-07, quando a Fase 12 voltou a ser proposta. Ele vale só como referência para retomar a fase, possivelmente com um modelo mais simples. O emissor que o implementava (`common/events.mh`) foi retirado do código e está guardado em [`emissor-e-batimento.patch`](emissor-e-batimento.patch). Os nomes em inglês que ele cita não estão mais no glossário: estão em [`trechos-retirados.md`](trechos-retirados.md).

Contrato dos eventos e do status dos processos do Dracarys (Fase 12, entrega F12-E01). Ele responde, numa instância, a três perguntas sem abrir bancos nem ler logs em texto livre: quem está fazendo o quê agora, o que foi feito e se algo parou. As decisões D1 a D6 estão no [spec da Fase 12](../spec.md); a sonda que sustenta o formato está na [investigação do MHL](../../../doc/investigacao-mhl-3.md#observabilidade-f12-t01). Os nomes em inglês estão no [glossário](trechos-retirados.md).

O emissor comum é `src/agents/common/events.mh` (`Events` e `Status`). A API, em C#, segue o mesmo esquema no evento `command.requested` (F12-T09).

## Arquivos

Tudo fica no diretório de dados da instância, `DRACARYS_DATA_DIR`:

```text
DRACARYS_DATA_DIR/
  events/<agent>/<process>-<YYYY-MM-DD>.jsonl   um evento por linha, um arquivo por agente, papel e dia (UTC)
  status/<agent>-<process>.json                 o batimento de um processo de longa duração
  status/<agent>-<process>-<key>.json           o de um processo curto que roda em várias cópias ao mesmo tempo
```

- **Um arquivo de eventos por papel, não por processo.** Os processos do mesmo papel, como os processos de execução do Drogon, acrescentam ao mesmo arquivo do dia. A sonda F12-T01 mostrou que o `fs.append` grava cada linha numa única escrita com `O_APPEND`: com até quatro processos e linhas de 1 MiB, nenhuma linha saiu rasgada ou misturada, no macOS e no Linux. O campo `session` separa os processos dentro do arquivo. A data do nome é a data UTC do `ts` do evento.
- **O status é reescrito de forma atômica.** O emissor grava o texto em `<arquivo>.tmp`, ao lado, e o troca pelo arquivo com `mv -f` pelo `Shell` (no Windows, `Move-Item -Force`, a homologar na Fase 11). Um leitor nunca vê o arquivo vazio ou pela metade, o que acontecia com o `fs.write` direto (sonda F12-T01). Uma troca que falha conta como um batimento perdido e não derruba o processo.
- **Ninguém lê o SQLite de outro agente** (D1). As ferramentas de operação (`operations/status.mh` e `operations/trace.mh`, F12-T07 e F12-T08) leem só estes arquivos e, para a frota, as refs do GitHub (D3).

## Identidade do processo

Cada processo declara uma vez quem é, com `Events.start(source)`, antes do primeiro evento ou status:

| Campo de `EventSource` | O que é | Exemplo |
|---|---|---|
| `agent` | O agente: `drogon`, `raven`, `gendry`, `samwell` ou `api`. | `drogon` |
| `process` | O papel do processo, em minúsculas, com letras, dígitos e hífens. | `drogon`, `worker`, `raven-sync`, `raven-a2a-drogon` |
| `key` | Opcional. Distingue as cópias simultâneas de um processo curto e entra só no nome do arquivo de status. | o `command_id` do processo de execução do Drogon |
| `interval_seconds` | Opcional. O intervalo do loop, base da regra `stale` (ver "Status"). | `32` |

- Os loops chamam `Events.start` no `on session_start`, depois da validação da configuração (`DrogonLoop.start` e `SyncLoop.start`). O processo de execução do Drogon chama `Execution.observe` no step `Validate`, com `key` igual ao comando; uma `key` fora do formato só deixa o processo sem status, sem mudar o fluxo.
- A identidade fica num `memory` `kv` do processo, como o banco escolhido em `common/db.mh`. Num `mhl run`, ela dura o processo inteiro, voltas do loop incluídas. Numa skill servida por `mhl serve a2a`, o `kv` não passa de uma chamada para a seguinte (sonda F12-T01), então cada skill chama `Events.start` no seu step.
- `instance` vem de `DRACARYS_INSTANCE_ID` e `session` do `context.session_id`, lidos a cada evento. No loop, a sessão é a mesma do início ao fim do processo; numa skill servida, é a da chamada; fora de uma execução (`mhl test`), é `""`.
- Sem `Events.start`, `Events.emit`, `Status.write` e `Status.clear` não gravam nada e devolvem `false`. Assim o código de `lib/` pode informar a etapa sem saber se o processo liga a observabilidade, e os testes de `lib/` não gravam arquivos. Um evento ou um relatório fora do contrato falha mesmo assim, para que esses testes o peguem.
- Os testes usam `Events.start_test(source, data_dir)`, que grava num diretório temporário, e `Events.stop()`, que esquece a identidade.

## Evento

Uma linha JSON por fato de domínio, nunca por volta ociosa do loop. As chaves saem em ordem alfabética (`json.stringify`). O emissor é `Events.emit(event, fields)`, de nível `info`, com `Events.warn` e `Events.error` para os outros níveis.

### Campos fixos

Todo evento tem:

| Campo | Conteúdo |
|---|---|
| `ts` | Instante UTC, RFC 3339 com `Z` e resolução de segundo (`time.now()` do MHL; `DRACARYS_CLOCK_OFFSET` o desloca nos testes). Dentro do mesmo segundo, a ordem é a das linhas do arquivo. |
| `level` | `info`, `warn` ou `error`. |
| `agent` | O agente da identidade. |
| `instance` | `DRACARYS_INSTANCE_ID`, ou `""` quando a variável falta. |
| `process` | O papel da identidade. |
| `session` | O `context.session_id`. |
| `event` | O nome estável do fato, em minúsculas, com pelo menos dois segmentos separados por ponto (`attempt.finished`, `pull_request.opened`). |

### Chaves de correlação

Presentes quando o fato as conhece:

| Campo | Tipo | O que liga |
|---|---|---|
| `command_id` | texto | O comando do Drogon (o `execution_id` da API e da issue). É a raiz de um caso. |
| `automation_id` | texto | A automação do monorepo. |
| `attempt` | número | A tentativa: do comando, no Drogon; da correção, no Gendry; do ciclo, no Samwell. |
| `issue_number` | número | A issue de correção. |
| `notification_id` | texto | A notificação A2A, igual nas retentativas da entrega. |
| `candidate_id` | texto | A candidata do Gendry (`candidate-<issue>-<NN>`). |
| `pr_number` | número | O pull request aberto pelo Raven. |
| `cycle_id` | número | O ciclo de migração do Samwell (a linha `cycle`). |
| `ref` | texto | Uma ref do monorepo: a reserva, a migração, o bloqueio ou `refs/dracarys/available`. |

### Desfecho

| Campo | Conteúdo |
|---|---|
| `outcome` | O desfecho do fato, numa palavra do catálogo (`succeeded`, `failed`, `created`, `found`…). |
| `code` | O código de falha ou de classificação (`ELEMENT_NOT_FOUND`, `GIT_TRANSIENT`, `AI_TIMEOUT`…). |
| `message` | Um texto curto para pessoas. Passa pelo `Shell.summary` (os últimos 2000 caracteres). |

### Campos de domínio

Só estes, além dos anteriores. O emissor recusa outro nome, para que as chaves continuem estáveis para um coletor externo (D6):

| Campo | Tipo | Uso |
|---|---|---|
| `stage` | texto | A etapa de uma tentativa ou do processo (`build`, `ai`, `validation`). |
| `operation` | texto | A operação: a skill A2A de uma entrega, a operação `git` de uma sincronização, a rota da API. |
| `sender` | texto | O remetente de uma notificação recebida pelo Raven. |
| `branch` | texto | Uma branch do monorepo. |
| `version` | texto | Um commit completo ou o id de uma candidata. |
| `failure_class` | texto | A classe da triagem (`transient`, `fixable`, `no_action`) ou da política de falhas do Gendry. |
| `exit_code` | número | O código de saída de um processo. |
| `reserved_until` | texto | O prazo de uma reserva. |
| `check` | texto | O nome de uma verificação (`build`, `tests`, `ca1416`). |
| `count` | número | Uma quantidade (arquivos vencidos apagados, execuções fechadas). |

### Regras

- **Valores.** Cada campo tem o tipo das tabelas acima, texto ou número. Um campo `null` fica fora da linha. Nada de objetos nem listas: o evento fica plano para o `jq` e para um coletor.
- **Sem segredos.** Os campos levam identificadores, nunca valores de ambiente. O mascaramento do runtime vale para o stdout e para o checkpoint, mas **não para os arquivos** (sonda F12-T01). Por isso o emissor ainda troca por `[REDACTED]`, em todo texto do evento e do status, o valor de cada credencial de `CommonVariables.credential_names()` presente no ambiente do processo, lida com `sensitive: true` no ponto de uso.
- **Eco no stdout.** O emissor repete a mesma linha JSON no stdout com `log()`, sem prefixo, para que o `docker logs` e um coletor a leiam como JSON (`jq -R 'fromjson? | select(.command_id == "…")'`). Com `mhl run --format jsonl`, a linha vai no campo `text` de um evento `log` (`jq -r 'select(.type == "log") | .text | fromjson?'`).
- **Falhas do emissor.** Um nome de evento, um campo ou um valor fora do contrato é erro de programação, e `Events.emit` falha; a mensagem cita os nomes, nunca os valores. Uma falha de escrita no arquivo não derruba o fluxo: vira um aviso no stdout, e o evento ainda sai no stdout.

## Catálogo

Os nomes por agente e processo. "Campos" lista as chaves além das fixas; o nível é `info` salvo indicação. Os eventos do Drogon e do Raven entram na F12-T05; os do Gendry e do Samwell, na F12-T06, já no fluxo de cada um.

### Comuns aos loops (`drogon`, `raven-sync`, `gendry`, `samwell`)

| Evento | Quando | Campos |
|---|---|---|
| `process.started` | O loop validou a configuração e começou. | — |
| `iteration.failed` (`error`) | Uma volta falhou e o loop segue. | `message` |
| `events.expired` | A limpeza apagou arquivos de eventos vencidos. | `count` |

### Comuns aos remetentes de notificações (`drogon`, `gendry`, `samwell`)

| Evento | Quando | Campos |
|---|---|---|
| `delivery.recorded` | Uma entrega A2A foi gravada, antes do primeiro envio. | `notification_id`, `operation`, e a chave do assunto (`command_id` e `issue_number`, `issue_number` ou `cycle_id`) |
| `delivery.changed` (`info`; `warn` numa falha passageira; `error` numa recusa ou num 401) | Uma entrega mudou de situação ou foi reenviada. | `notification_id`, `operation`, `outcome` (`pending`, `sent` ou `terminal`), `code` (o tipo da resposta, `A2aOutcomeKind`: `Completed`, `InProgress`, `Unauthorized`, `Refused`, `UnknownTask`, `Transport` ou `Unexpected`), `message` |

### Drogon, loop (`agent: drogon`, `process: drogon`)

| Evento | Quando | Campos |
|---|---|---|
| `command.orphaned` (`warn`) | Um comando `running` com o prazo vencido foi recuperado. | `command_id`, `attempt` (as tentativas feitas), `outcome` (`pending` ou `failed`), `code` (`INTERRUPTED` quando terminou) |
| `catalog.loaded` | O catálogo de um commit foi carregado. | `version`, `count` (automações), `message` |
| `catalog.problem` (`warn`) | Uma automação ou um perfil ficou fora do catálogo. | `version`, `automation_id`, `message` |
| `catalog.refused` (`error`) | Um commit sem índice válido; o catálogo anterior continua. | `version`, `message` |
| `command.reserved` | Um comando foi reservado e o seu processo de execução partiu. | `command_id`, `automation_id`, `reserved_until` |
| `command.released` (`error`) | O processo de execução não partiu e o comando voltou a `pending`. | `command_id`, `code` (`START_FAILED`), `message` |
| `command.classified` | A triagem de um comando que falhou. | `command_id`, `automation_id`, `code`, `failure_class` |
| `issue.opened` | A issue de correção foi aberta, ou achada aberta, e gravada no comando. | `command_id`, `automation_id`, `issue_number`, `outcome` (`created` ou `found`) |
| `issue.failed` (`error`) | A issue não pôde ser aberta; tenta de novo na volta seguinte. | `command_id`, `message` |

### Drogon, processo de execução (`agent: drogon`, `process: worker`)

| Evento | Quando | Campos |
|---|---|---|
| `version.pinned` | A versão do comando foi fixada. | `command_id`, `automation_id`, `version` |
| `build.finished` (`warn` na falha) | A compilação terminou. | `command_id`, `outcome` (`succeeded` ou `failed`), `message` |
| `attempt.started` | Uma tentativa começou. | `command_id`, `automation_id`, `attempt` |
| `attempt.finished` (`warn` na falha) | Uma tentativa terminou. | `command_id`, `attempt`, `outcome` (`succeeded` ou `failed`), `code`, `exit_code`, `message` |
| `command.finished` (`warn` na falha) | O comando chegou ao estado terminal. | `command_id`, `automation_id`, `outcome`, `code`, `attempt`, `version`, `message` |
| `command.released` | Sem versão disponível, o comando voltou a `pending`. | `command_id`, `outcome` (`released`) |
| `command.discarded` (`warn`) | A reserva não era, ou deixou de ser, deste processo; nada foi gravado. | `command_id`, `message` |

### Three-Eyed Raven, sincronização (`agent: raven`, `process: raven-sync`)

| Evento | Quando | Campos |
|---|---|---|
| `sync.interrupted` (`warn`) | Na partida, execuções deixadas `in_progress` foram fechadas. | `count` |
| `sync.attempt_failed` (`warn`) | Uma tentativa da sincronização falhou. | `attempt`, `operation` (`clone`, `fetch` ou `pull`), `code` (`GIT_TRANSIENT` ou `GIT_PERMANENT`), `message` |
| `sync.finished` (`warn` na falha) | Uma execução da sincronização terminou. | `branch`, `outcome` (`succeeded` ou `failed`), `attempt` (as tentativas), `operation` (a que falhou), `version` (o commit), `message` |
| `version.available` | `refs/dracarys/available` passou a outro commit. | `ref`, `version`, `branch` |

### Three-Eyed Raven, skills A2A (`agent: raven`, `process: raven-a2a-drogon`, `raven-a2a-gendry` ou `raven-a2a-samwell`)

| Evento | Quando | Campos |
|---|---|---|
| `notification.received` | Uma notificação nova foi gravada (não se repete no reenvio). | `notification_id`, `operation` (`RegisterIssue` ou `OpenPullRequest`), `sender` |
| `notification.refused` (`warn`) | A skill recusou a entrada, de forma definitiva. | `notification_id`, `operation`, `message` |
| `notification.retry` (`warn`) | Uma falha passageira do lado do Raven; o remetente reenvia. | `notification_id`, `operation`, `message` |
| `issue.registered` | `RegisterIssue`: o vínculo entre a issue e a execução foi gravado. | `notification_id`, `issue_number`, `command_id` |
| `pull_request.opened` | `OpenPullRequest`: o PR foi aberto ou recuperado. | `notification_id`, `issue_number` ou `automation_id`, `pr_number`, `branch`, `version` (o commit validado), `outcome` (`created` ou `found`) |
| `pull_request.revalidate` | `OpenPullRequest`: a branch não aponta para o commit validado. | `notification_id`, `issue_number` ou `automation_id`, `branch`, `version`, `message` |

### Gendry (`agent: gendry`, `process: gendry`; `worker` para os processos por issue)

| Evento | Quando | Campos |
|---|---|---|
| `issue.ignored` | A automação da issue não está em `GENDRY_ENABLED_AUTOMATIONS` (CO-04). | `issue_number`, `automation_id` |
| `issue.insufficient_data` (`warn`) | O corpo da issue não tem os dados exigidos; a issue foi comentada (CO-05). | `issue_number`, `code` (`AUTOMATION_ID_MISSING`, `AUTOMATION_UNKNOWN` ou `FIELD_MISSING:<name>`) |
| `issue.skipped` | A issue está reservada por outra instância ou já em revisão. | `issue_number`, `ref`, `outcome` (`held` ou `in_review`) |
| `reservation.claimed` | A reserva da issue foi obtida, assumida ou renovada. | `issue_number`, `ref`, `outcome` (`Reserved`, `TakenOver`, `Owned` ou `Renewed`) |
| `reservation.lost` (`warn`) | A reserva deixou de ser desta instância. | `issue_number`, `ref` |
| `reservation.released` | A reserva foi liberada. | `issue_number`, `ref` |
| `fix.attempt_started` | Uma tentativa de correção começou. | `issue_number`, `attempt`, `automation_id`, `branch` |
| `fix.stage` | A tentativa entrou numa etapa: `reservation`, `branch`, `ai`, `verification`, `candidate`, `validation`, `publication`, `handoff` ou `closing`. | `issue_number`, `attempt`, `stage` |
| `fix.ai_finished` (`warn` na falha) | A IA terminou. | `issue_number`, `attempt`, `outcome`, `code` (`AI_*`), `message` |
| `candidate.created` | A candidata foi exportada para `candidates/<id>.tar`. | `issue_number`, `attempt`, `candidate_id`, `version` (o commit) |
| `validation.requested` | A validação da candidata foi pedida à API. | `issue_number`, `candidate_id`, `command_id` (o novo comando) |
| `validation.finished` (`warn` na falha) | A validação terminou. | `issue_number`, `candidate_id`, `command_id`, `outcome`, `code` |
| `branch.pushed` | A branch da correção foi publicada. | `issue_number`, `branch`, `version` |
| `fix.failure` (`warn`; `error` nas classes `Credential` e `Halt`) | Uma falha de uma etapa, com a ação da política de falhas. | `issue_number`, `attempt`, `stage`, `code`, `failure_class` (`FixFailureKind`), `outcome` (`FixAction`), `message` |
| `fix.attempt_finished` (`warn` na falha) | A tentativa terminou. | `issue_number`, `attempt`, `outcome` (`handed_off`, `failed` ou `interrupted`), `code` |
| `issue.in_review` | A issue foi marcada Em revisão com o PR. | `issue_number`, `pr_number` |
| `issue.fix_failed` (`warn`) | A issue recebeu `dracarys:fix-failed`. | `issue_number`, `attempt`, `code` |

### Samwell Tarly (`agent: samwell`, `process: samwell`)

Os nomes seguem o [spec da Fase 09](../../fase-09-samwell/spec.md); a F12-T06 os confere quando o fluxo existir.

| Evento | Quando | Campos |
|---|---|---|
| `cycle.skipped` | O ciclo do dia não reservou: perfil de destino ausente do índice, ou o dia já é de outra instância. | `ref`, `code`, `message` |
| `cycle.reserved` | O ciclo do dia foi reservado, ou retomado, com a automação e o commit de origem. | `cycle_id`, `ref`, `automation_id`, `version`, `outcome` (`reserved` ou `resumed`) |
| `cycle.no_candidate` | Não há automação elegível. | `cycle_id`, `ref` |
| `migration.stage` | O ciclo entrou numa etapa: `selection`, `assessment`, `migration`, `validation`, `publication` ou `notification`. | `cycle_id`, `attempt`, `stage` |
| `assessment.finished` | A avaliação das dependências terminou. | `cycle_id`, `automation_id`, `outcome` (`compatible` ou `blocked`), `code`, `count` (dependências) |
| `verification.finished` (`warn` na falha) | Uma verificação da candidata terminou. | `cycle_id`, `check`, `outcome` (`passed`, `failed` ou `skipped`), `code` |
| `migration.blocked` (`warn`) | A migração ficou bloqueada, com a ref do bloqueio. | `cycle_id`, `automation_id`, `version`, `ref`, `code`, `message` |
| `branch.pushed` | A branch de migração foi publicada. | `cycle_id`, `automation_id`, `branch`, `version` |
| `cycle.closed` | O ciclo terminou. | `cycle_id`, `automation_id`, `outcome` (`published`, `blocked`, `failed` ou `no_candidate`), `pr_number`, `code` |

### API (`agent: api`, `process: api`)

| Evento | Quando | Campos |
|---|---|---|
| `command.requested` | `POST /v1/executions` ou `POST /v1/internal/validations` gravou um comando, ou devolveu o de uma `Idempotency-Key` repetida. | `command_id`, `automation_id`, `operation` (`executions` ou `validations`), `candidate_id` e `issue_number` (validação), `outcome` (`created` ou `replayed`) |

## Caso

O `command_id` da execução que falhou é a raiz do caso. O `trace.mh` (F12-T08) segue os vínculos:

```text
API command.requested ─ command_id ─► Drogon command.reserved, attempt.*, command.finished, command.classified
                                      issue.opened (command_id → issue_number)
                                      ├─► Raven issue.registered (issue_number, command_id)
                                      └─► Gendry issue_number: reservation.*, fix.*, candidate.created
                                            validation.requested (candidate_id → command_id da validação) ─► Drogon do novo comando
                                            branch.pushed, delivery.recorded (notification_id)
                                            ├─► Raven pull_request.opened (notification_id, issue_number → pr_number)
                                            └─► Gendry issue.in_review (pr_number)
```

Na migração, a raiz é o `cycle_id` com a `ref` do dia; o PR liga ao `automation_id` e à branch. A sincronização se liga às execuções pela `version`.

## Status

### Formato

O processo escreve com `Status.write(report)`, em que `report` (`StatusReport`) traz `work`, e opcionalmente `iteration`, `busy`, `details` e `stale_after`. `Status.clear()` apaga o arquivo do processo, e `Status.remove(data_dir, agent, process, key)` apaga o de outro, como faz o loop do Drogon.

```json
{
  "agent": "drogon",
  "busy": true,
  "details": {"catalog_commit": "…", "started": 1},
  "heartbeat_at": "2026-12-07T16:00:02Z",
  "instance": "ec2-sa-east-1a",
  "interval_seconds": 32,
  "iteration": 17,
  "key": null,
  "pid": 4711,
  "process": "drogon",
  "session": "fa95fd9d0b7b8ca307fc661eec29fa55",
  "stale_after": "2026-12-07T16:01:38Z",
  "started_at": "2026-12-07T15:56:37Z",
  "versions": {"dracarys": "unknown", "mhl": "mhl 3.2.0"},
  "work": [{"attempt": 1, "id": "019…", "kind": "command", "since": "2026-12-07T16:00:01Z", "stage": "running"}]
}
```

| Campo | Conteúdo |
|---|---|
| `agent`, `instance`, `process`, `key`, `session` | A identidade, como nos eventos; `key` é `null` num processo de longa duração. |
| `pid` | O `os.pid()` do processo. |
| `started_at` | O início da execução (`context.started_at`). |
| `heartbeat_at` | O instante desta escrita. |
| `interval_seconds` | O intervalo do loop declarado na identidade, ou `null`. |
| `stale_after` | O instante a partir do qual o status está `stale` (ver a regra). |
| `iteration` | A volta do loop (`0` na partida e nos processos curtos). |
| `busy` | Se a última volta teve trabalho; sem valor no relatório, se `work` não está vazio. |
| `work` | O que o processo tem em mãos: `kind` (`command`, `sync`, `issue`, `cycle`), `id`, `stage`, `since` (o início do item, mantido entre as escritas enquanto o mesmo item segue em mãos) e, quando há, `attempt`. |
| `details` | Fatos para quem lê, num objeto plano só com identificadores, instantes e contagens. No loop do Drogon: os contadores da última volta (`catalog_commit`, `recovered`, `started`, `classified`, `issues`, `notified`, `delivered`, `cleaned`) e `failed`, se ela falhou. Na sincronização do Raven: a última execução terminada (`last_sync_run`, `last_sync_at`, `last_sync_status`, `last_sync_commit`, `last_sync_failed_operation`). |
| `versions` | `mhl` (a saída de `mhl version`, lida uma vez por processo) e `dracarys` (a `version` de `src/deployment/manifest.json`, da Fase 10, ou `unknown`). |

### Estado e regra do `stale`

O estado é uma regra pura (`Status.state`), igual para o `status.mh` e para o healthcheck:
- `stale` quando o instante atual passou de `stale_after`;
- senão, `active` quando `work` não está vazio;
- senão, `idle`.

O escritor calcula `stale_after`. O padrão é `heartbeat_at + 3 × interval_seconds`, os "três intervalos do loop" do spec. O intervalo de cada loop é a maior distância esperada entre dois batimentos em operação normal:

| Processo | Quando escreve | `interval_seconds` | `stale_after` |
|---|---|---|---|
| `drogon` (loop) | Na partida (volta 0) e no fim de cada volta, antes da espera. | `2 + DROGON_HTTP_TIMEOUT`: a espera de 2 s mais uma chamada HTTP lenta. | o padrão |
| `worker` do Drogon | Na validação (etapa `starting`) e em cada etapa (`version`, `build`, `attempt`, com a tentativa); apaga o arquivo ao terminar, com ou sem falha (`on session_end` e `on stop_failure`). | — | o prazo da reserva (`reserved_until`): depois dele, o comando é órfão. |
| `raven-sync` | Na partida, no início de cada sincronização (`busy`, com o item `sync` da `RAVEN_BRANCH`) e no fim (ocioso, com a última sincronização em `details`). | `RAVEN_INTERVAL` | no início da sincronização, o padrão mais o orçamento dela (`RAVEN_MAX_ATTEMPTS × 2 × RAVEN_ATTEMPT_TIMEOUT`), no máximo um ano; no fim, o padrão. |
| `gendry`, `samwell` (loops) | Na partida e a cada volta (F08-T06, Fase 09). | a definir com cada loop | o padrão |

- Um processo curto (o de execução do Drogon, o worker do Gendry) escreve o próprio arquivo, com `key`, e o apaga ao terminar. Se ele morrer, o arquivo fica e aparece `stale` depois do prazo; o loop do Drogon apaga o status de um comando que já não está `running`, na mesma limpeza da pasta de trabalho.
- Os servidores A2A não têm status: a saúde deles é o Agent Card (F12-T10).
- O healthcheck do compose (F12-T10) aplica a mesma regra ao arquivo do loop do serviço.

## Retenção

- `DRACARYS_EVENTS_RETENTION`, comum a todos os agentes: `<n>d`, com `n` inteiro de 1 a 99999 dias, e padrão `30d` (D4). Defina o mesmo valor em todos os serviços.
- `Events.cleanup()` faz a limpeza e emite `events.expired`, com `count`, quando apaga algum arquivo. Uma falha vira um aviso e nunca derruba o loop.
- Um arquivo `<process>-<YYYY-MM-DD>.jsonl` vence quando a data do nome é anterior à data UTC de `agora − n dias`. Com `30d`, em 2026-12-07 vencem os arquivos até 2026-11-06, e os de 2026-11-07 em diante ficam.
- Cada loop (`drogon`, `raven-sync`, e os do Gendry e do Samwell) apaga, a cada volta, os arquivos vencidos de **todos** os agentes em `events/`, inclusive os da API e dos servidores A2A, que não têm loop. A operação é idempotente: dois loops apagando ao mesmo tempo não se atrapalham. Um nome fora do padrão nunca é apagado.
- O status não tem retenção: é o estado corrente, reescrito ou apagado pelo próprio processo.

## Limitações conhecidas

- **Eco no stdout das skills servidas.** O `mhl serve a2a` 3.2.0 descarta o que uma skill escreve com `log()` e `log.*` (sonda F12-T01, seções 3 e 5). Nos servidores `raven-a2a-*`, os eventos vão só para o arquivo, e o F12-CA08 não vale para o stdout desses serviços. O caso é a [solicitação 10](../../../doc/solicitacoes-mhl/resolvidas/saida-das-skills-servidas.md), resolvida no MHL 3.3.1: o servidor passa a escrever no stdout o `log()` e o `log.*` das skills, mascarados e com o id da tarefa ([verificação](../../../doc/investigacao-mhl-3.md#verificação-do-mhl-331-solicitação-10)). Com o 3.3.1 adotado, o F12-CA08 vale também para esses serviços, e o contorno com `fs.append` em `/dev/stdout` deixa de ser necessário.
- **Windows.** A troca atômica com `Move-Item -Force` e o `fs.append` concorrente no NTFS ficam para a homologação da Fase 11.
- **Resolução do `ts`.** O relógio do MHL tem resolução de segundo. Dentro do mesmo segundo, a ordem dos eventos de um arquivo é a das linhas.
- **Versão do Dracarys.** Vem do manifesto da Fase 10 (`src/deployment/manifest.json`); até ele existir, o status traz `unknown`.
