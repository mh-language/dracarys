# Fase 07: Issues de correção e notificações A2A

## Objetivo
Implementar o passo 6 do Drogon: abrir a issue de correção quando a triagem marcou a falha como `corrigivel` e notificar o Three-Eyed Raven. Implementar também o mecanismo comum de notificações entre agentes:
- do lado do remetente, entregas pendentes persistidas no SQLite e reenviadas com o mesmo identificador;
- o cliente A2A por `http.post` JSON-RPC (`message/send` e `tasks/get`);
- do lado do Raven, um `mhl serve a2a` por remetente, cada um com seu token;
- registro idempotente das notificações no SQLite do Raven.

## Dependências
- Fase 05: execução e triagem.
- Fase 03: GitHubSimulado com tokens.
- Fase 00: envelope A2A confirmado.

## Cenários cobertos
EX-09. A notificação do Drogon segue a tabela "Notificações entre agentes" da `solucao.md`.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F07-E01 | Cliente GitHub REST, parte de issues: criar, listar por label e estado, labels e comentários | `src/agentes/comum/github.mh` |
| F07-E02 | Modelo do corpo da issue e abertura sem duplicidade | `src/agentes/drogon/issues.mh` |
| F07-E03 | Cliente A2A JSON-RPC sobre `http.*` | `src/agentes/comum/a2a.mh` |
| F07-E04 | Entregas pendentes do remetente (estados, reenvio e resposta terminal) | `src/agentes/comum/entregas.mh` |
| F07-E05 | Skill do Raven para o Drogon | `src/agentes/raven/a2a-drogon/RegistrarIssue.mh` |
| F07-E06 | Serviços `raven-a2a-drogon` e `validar-*` no compose E2E | `src/testes/e2e/compose.teste.yml` |
| F07-E07 | Testes MHL e cenário E2E EX-09 | `src/agentes/**/*.test.mh`, `src/testes/e2e/issues.test.mh` |

## Tarefas
- [ ] **F07-T01** Escrever `github.mh`, parte de issues, com `GITHUB_API_URL` e `DRACARYS_MONOREPO`. O token é lido do ambiente no ponto de uso (`env("DROGON_GITHUB_TOKEN")`) e nunca guardado em `var`. Um status não-2xx vira falha com o código HTTP e a mensagem, sem o token. (F07-E01)
- [ ] **F07-T02** Escrever o modelo da issue, com o mesmo formato da issue #42 da fixture:
  - título;
  - seção `## Dados da falha` com um bloco YAML (`automacao_id`, `execucao_id`, `versao_executada`, `codigo_falha`);
  - `## Como reproduzir`, com os parâmetros;
  - `## Resultado observado`, com a mensagem da falha e a saída;
  - `## Resultado esperado`, com o último resultado bem-sucedido conhecido ou um texto padrão;
  - label `dracarys:correcao`. (F07-E02)
- [ ] **F07-T03** Abrir a issue sem duplicidade:
  - antes de criar, procurar as issues abertas com a label e o mesmo `execucao_id` no corpo;
  - depois de criar, gravar o número e a URL no comando e preencher `resultado.issue_url`.

  Um reinício entre a criação e o registro não duplica a issue. (F07-E02)
- [ ] **F07-T04** Escrever `a2a.mh`:
  - `enviar(destino, skill, entrada, id_notificacao)` monta o envelope `message/send` confirmado na Fase 00 (F00-T10). O `destino` traz a URL e o **nome** da variável do token, nunca o valor;
  - `consultar(destino, tarefa)` chama `tasks/get`;
  - `interpretar(resposta)` lê o JSON em `artifacts[0].parts[0].text` e classifica o desfecho:
    - tarefa `completed`: resposta da skill;
    - tarefa `submitted` ou `working`: consultar de novo;
    - HTTP 401: erro de configuração do token, registrado e sem reenvio automático;
    - erro JSON-RPC `-32602` ou tarefa `failed`: recusa definitiva, terminal com o motivo;
    - erro JSON-RPC `-32001` (tarefa desconhecida, por exemplo depois de um reinício do servidor): reenviar com o mesmo `id_notificacao`;
    - falha de transporte (exceção do `http.post`): tentar de novo no próximo ciclo.

  O token é lido com `env()` no ponto de uso, dentro da tool. Os timeouts vêm de env. O servidor não deduplica por `messageId`, então a idempotência fica na skill, pela chave `id_notificacao`. (F07-E03)
- [ ] **F07-T05** Escrever `entregas.mh`, a tabela `entrega` em cada remetente: `id_notificacao` UUID v7, `operacao`, `payload`, `status` (`pendente`, `enviada` ou `terminal`), `tarefa_a2a`, `tentativas`, `resposta` e `atualizada_em`.
  - `registrar` grava a entrega antes de qualquer envio.
  - `processar` envia ou consulta; se a tarefa for desconhecida, por exemplo depois de um reinício do servidor, reenvia com o mesmo `id_notificacao`; ao receber uma resposta terminal, grava `terminal`.
  - Um backoff simples por `tentativas` espaça os reenvios. (F07-E04)
- [ ] **F07-T06** Escrever `RegistrarIssue`:
  - workflow tipado (`id_notificacao`, `monorepo`, `issue_numero`, `execucao_id`) com `output:` declarado;
  - grava a notificação por `INSERT … ON CONFLICT(id_notificacao) DO NOTHING` e o vínculo issue↔execução;
  - devolve `{status: "registrada"}`, a mesma resposta para entregas repetidas.

  O diretório `a2a-drogon/` contém só essa skill e as importações necessárias. (F07-E05)
- [ ] **F07-T07** No compose:
  - o serviço `raven-a2a-drogon` roda `mhl serve a2a --addr :8710 src/agentes/raven/a2a-drogon`, com o token em `MHL_SERVE_TOKEN` no ambiente do serviço (nunca em `--token`, que expõe o valor no argv), depois de `validar-raven`;
  - o Drogon recebe `DROGON_RAVEN_URL` e `DROGON_RAVEN_TOKEN`. (F07-E06)
- [ ] **F07-T08** Integrar ao loop do Drogon: depois da triagem `corrigivel`, abrir a issue, registrar a entrega `RegistrarIssue` e processar as entregas pendentes a cada iteração.
- [ ] **F07-T09** Escrever os testes MHL (modelo da issue, interpretação da resposta A2A e transições da entrega) e o E2E EX-09 com `layout-alterado`. (F07-E07)
- [ ] **F07-T10** Registrar em `solucao.md` a decisão de um servidor A2A por remetente, com referência à solicitação `doc/solicitacoes-mhl/principal-no-a2a.md`, já escrita na Fase 00 (F00-T16).

## Resultado esperado
Uma execução normal que falha com um código corrigível gera uma issue padronizada no monorepo e uma notificação ao Raven, que registra o vínculo uma única vez. Reinícios e perdas de resposta não duplicam a issue nem a notificação.

## Critérios de aceite
- **F07-CA01 (EX-09)**
  - Dada uma execução de A com `layout-alterado` (falha `ELEMENTO_AUSENTE`, configurada em `abrir_issue`),
  - quando o Drogon avalia a falha,
  - então:
    - o resultado fica no SQLite;
    - uma issue é aberta no GitHubSimulado, com o corpo padronizado (`automacao_id`, `execucao_id`, `versao_executada` e `codigo_falha`) e a label `dracarys:correcao`;
    - a consulta da execução traz `resultado.issue_url`;
    - o Raven registra o número da issue e o `execucao_id`.
- **F07-CA02**
  - Dado o Drogon encerrado depois de criar a issue e antes de registrar o número,
  - quando ele reinicia,
  - então continua existindo uma única issue para aquele `execucao_id`.
- **F07-CA03**
  - Dada uma notificação reenviada com o mesmo `id_notificacao`,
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
  - Dada uma falha `transitoria` (EX-10),
  - quando o Drogon conclui a triagem,
  - então nenhuma issue e nenhuma entrega são criadas.

## Verificação
```sh
mhl lint src/agentes && mhl test src/agentes
docker compose -f src/testes/e2e/compose.teste.yml up -d --build
mhl test src/testes/e2e/issues.test.mh
```

## Fora do escopo e pendências
- As skills `AbrirPullRequest` (Fase 08) e `RegistrarRelease` (Fase 09).
- IN-06, a permissão real das credenciais, exige tokens reais do GitHub e fica pendente de ambiente externo.
