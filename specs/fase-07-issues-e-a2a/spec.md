# Fase 07: Issues de correção e notificações A2A

## Objetivo
Implementar o passo 6 do Drogon: abrir a issue de correção quando a triagem marcou a falha como `fixable` e notificar o Three-Eyed Raven. Implementar também o mecanismo comum de notificações entre agentes:
- do lado do remetente, entregas pendentes persistidas no SQLite e reenviadas com o mesmo identificador;
- o cliente A2A por `http.post` JSON-RPC (`message/send` e `tasks/get`);
- do lado do Raven, um `mhl serve a2a` por remetente, cada um com seu token;
- registro idempotente das notificações no SQLite do Raven.

## Dependências
- Fase 05: execução e triagem.
- Fase 03: FakeGitHub com tokens.
- Fase 00: envelope A2A confirmado.

## Cenários cobertos
EX-09. A notificação do Drogon segue a tabela "Notificações entre agentes" da `solucao.md`.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F07-E01 | Cliente GitHub REST, parte de issues: criar, listar por label e estado, labels e comentários | `src/agents/common/github.mh` |
| F07-E02 | Modelo do corpo da issue e abertura sem duplicidade | `src/agents/drogon/lib/issues.mh` |
| F07-E03 | Cliente A2A JSON-RPC sobre `http.*` | `src/agents/common/a2a.mh` |
| F07-E04 | Entregas pendentes do remetente (estados, reenvio e resposta terminal) | `src/agents/common/deliveries.mh` |
| F07-E05 | Skill do Raven para o Drogon | `src/agents/raven/a2a-drogon/RegisterIssue.mh` |
| F07-E06 | Serviços `raven-a2a-drogon` e `validate-*` no compose E2E | `src/tests/e2e/compose.test.yml` |
| F07-E07 | Testes MHL e cenário E2E EX-09 | `src/agents/**/*.test.mh`, `src/tests/e2e/issues.test.mh` |

## Tarefas
- [x] **F07-T01** Escrever `github.mh`, parte de issues, com `GITHUB_API_URL` e `DRACARYS_MONOREPO`. O token é lido do ambiente no ponto de uso (`env("DROGON_GITHUB_TOKEN")`) e nunca guardado em `var`. Um status não-2xx vira falha com o código HTTP e a mensagem, sem o token. (F07-E01)
- [x] **F07-T02** Escrever o modelo da issue, com o mesmo formato da issue #42 da fixture:
  - título;
  - seção `## Failure data` com um bloco YAML (`automation_id`, `execution_id`, `executed_version`, `failure_code`);
  - `## How to reproduce`, com os parâmetros;
  - `## Observed result`, com a mensagem da falha e a saída;
  - `## Expected result`, com o último resultado bem-sucedido conhecido ou um texto padrão;
  - label `dracarys:fix`. (F07-E02)
- [x] **F07-T03** Abrir a issue sem duplicidade:
  - antes de criar, procurar as issues abertas com a label e o mesmo `execution_id` no corpo;
  - depois de criar, gravar o número e a URL no comando e preencher `result.issue_url`.

  Um reinício entre a criação e o registro não duplica a issue. (F07-E02)
- [x] **F07-T04** Escrever `a2a.mh`:
  - `send(target, skill, input, notification_id)` monta o envelope `message/send` confirmado na Fase 00 (F00-T10). O `target` traz a URL e o **nome** da variável do token, nunca o valor;
  - `get_task(target, task)` chama `tasks/get`;
  - `interpret(response)` lê o JSON em `artifacts[0].parts[0].text` e classifica o desfecho:
    - tarefa `completed`: resposta da skill;
    - tarefa `submitted` ou `working`: consultar de novo;
    - HTTP 401: erro de configuração do token, registrado e sem reenvio automático;
    - erro JSON-RPC `-32602` ou tarefa `failed`: recusa definitiva, terminal com o motivo;
    - erro JSON-RPC `-32001` (tarefa desconhecida, por exemplo depois de um reinício do servidor): reenviar com o mesmo `notification_id`;
    - falha de transporte (exceção do `http.post`): tentar de novo na próxima iteração do remetente.

  O token é lido com `env()` no ponto de uso, dentro da tool. Os timeouts vêm de env. O servidor não deduplica por `messageId`, então a idempotência fica na skill, pela chave `notification_id`. (F07-E03)
- [x] **F07-T05** Escrever `deliveries.mh`, a tabela `delivery` em cada remetente: `notification_id` UUID v7, `operation`, `payload`, `status` (`pending`, `sent` ou `terminal`), `a2a_task`, `attempts`, `response` e `updated_at`.
  - `record` grava a entrega antes de qualquer envio.
  - `process` envia ou consulta; se a tarefa for desconhecida, por exemplo depois de um reinício do servidor, reenvia com o mesmo `notification_id`; ao receber uma resposta terminal, grava `terminal`.
  - Um backoff simples por `attempts` espaça os reenvios. (F07-E04)
- [x] **F07-T06** Escrever `RegisterIssue`:
  - workflow tipado (`notification_id`, `monorepo`, `issue_number`, `execution_id`) com `output:` declarado;
  - grava a notificação por `INSERT … ON CONFLICT(notification_id) DO NOTHING` e o vínculo issue↔execução;
  - devolve `{status: "registered"}`, a mesma resposta para entregas repetidas.

  O diretório `a2a-drogon/` contém só essa skill e as importações necessárias. (F07-E05)
- [x] **F07-T07** No compose:
  - o serviço `raven-a2a-drogon` roda `mhl serve a2a --addr :8710 src/agents/raven/a2a-drogon`, com o token em `MHL_SERVE_TOKEN` no ambiente do serviço (nunca em `--token`, que expõe o valor no argv), depois de `validate-raven`;
  - o Drogon recebe `DROGON_RAVEN_URL` e `DROGON_RAVEN_TOKEN`. (F07-E06)
- [x] **F07-T08** Integrar ao loop contínuo do Drogon, no processo principal, que guarda as credenciais: depois da triagem `fixable`, abrir a issue, registrar a entrega `RegisterIssue` e processar as entregas pendentes a cada iteração. O processo de execução não abre issue nem notifica.
- [x] **F07-T09** Escrever os testes MHL (modelo da issue, interpretação da resposta A2A e transições da entrega) e o E2E EX-09 com `changed-layout`. (F07-E07)
- [x] **F07-T10** Conferir a decisão de um servidor A2A por remetente nas "Decisões de implementação" da `solucao.md` contra o que a fase implementou. O `--principal-header` do MHL 3.1.0 não é usado: com um token compartilhado, um remetente poderia se declarar outro (decisão do usuário de 2026-12-06).
- [x] **F07-T11** Tratar a falha passageira do Raven como resposta de espera (decisão do usuário de 2026-12-06, "falha passageira no A2A"):
  - do lado do Raven, uma skill que captura uma falha passageira, como o banco ocupado (`SQLITE_BUSY`, `database is locked`), responde com a tarefa completa e `{status: "retry", reason}`, em vez de falhar. A regra vale para todas as skills do Raven; nesta fase, `RegisterIssue`. A recusa da entrada é conferida antes do banco, e as demais falhas continuam como tarefa `failed`;
  - do lado do remetente, `deliveries.mh` tem uma lista de respostas de espera por operação, com `retry` em todas. Essa resposta devolve a entrega a `pending`, sem passar a `terminal`, com `error` `retry: <reason>`, e ela é reenviada com o mesmo `notification_id` depois do backoff por `attempts`. `failed` e `rejected` continuam sendo recusas definitivas;
  - testes MHL da classificação da falha, da resposta `retry` da skill e da transição `sent -> pending` com reenvio pelo mesmo id, mais um teste de processo com um `mhl serve a2a` real cujo banco do Raven fica bloqueado por uma transação aberta e depois é liberado. (F07-E04, F07-E05, F07-E07)

## Resultado esperado
Uma execução normal que falha com um código corrigível gera uma issue padronizada no monorepo e uma notificação ao Raven, que registra o vínculo uma única vez. Reinícios e perdas de resposta não duplicam a issue nem a notificação.

## Critérios de aceite
- **F07-CA01 (EX-09)**
  - Dada uma execução de A com `changed-layout` (falha `ELEMENT_NOT_FOUND`, configurada em `open_issue`),
  - quando o Drogon avalia a falha,
  - então:
    - o resultado fica no SQLite;
    - uma issue é aberta no FakeGitHub, com o corpo padronizado (`automation_id`, `execution_id`, `executed_version` e `failure_code`) e a label `dracarys:fix`;
    - a consulta da execução traz `result.issue_url`;
    - o Raven registra o número da issue e o `execution_id`.
- **F07-CA02**
  - Dado o Drogon encerrado depois de criar a issue e antes de registrar o número,
  - quando ele reinicia,
  - então continua existindo uma única issue para aquele `execution_id`.
- **F07-CA03**
  - Dada uma notificação reenviada com o mesmo `notification_id`,
  - quando o Raven a recebe,
  - então devolve a mesma resposta e mantém um único vínculo.
- **F07-CA04**
  - Dado o `raven-a2a-drogon` reiniciado depois de aceitar a tarefa,
  - quando o Drogon consulta `tasks/get` e recebe tarefa desconhecida,
  - então reenvia com o mesmo id, e a entrega termina `terminal` com um vínculo.
- **F07-CA05**
  - Dada uma chamada ao `raven-a2a-drogon` com token errado,
  - quando enviada,
  - então é recusada, e nada é registrado.
- **F07-CA06**
  - Dada uma falha `transient` (EX-10),
  - quando o Drogon conclui a triagem,
  - então nenhuma issue e nenhuma entrega são criadas.
- **F07-CA07**
  - Dada uma falha passageira na gravação do Raven (o banco bloqueado por uma transação aberta),
  - quando o Drogon entrega `RegisterIssue`,
  - então:
    - a resposta é `{status: "retry", reason}`, numa tarefa completa;
    - a entrega volta de `sent` a `pending`, sem passar a `terminal`, e é reenviada com o mesmo `notification_id`;
    - quando o Raven se recupera, a entrega termina `terminal` com `registered`, com uma única notificação e um único vínculo.
  - Testes: `ca07_a_locked_raven_answers_retry_and_the_delivery_is_resent_with_the_same_id` em `src/agents/drogon/tests/notifications.test.mh` (loop do Drogon e `mhl serve a2a` reais), `a_locked_database_answers_retry_and_the_resend_registers_once_over_a2a` em `src/agents/raven/tests/notifications.test.mh` e `ca07_a_locked_raven_database_answers_retry_and_the_delivery_ends_registered` em `src/tests/e2e/issues.test.mh`.

## Verificação
```sh
mhl lint src/agents && mhl test src/agents
docker compose -f src/tests/e2e/compose.test.yml up -d --build
mhl test src/tests/e2e/issues.test.mh
```

## Fora do escopo e pendências
- A skill `OpenPullRequest`, do Gendry (Fase 08) e do Samwell (Fase 09). O `RegisterRelease` saiu em 2026-12-06, com a migração por pull request.
- IN-06, a permissão real das credenciais, exige tokens reais do GitHub e fica pendente de ambiente externo.
