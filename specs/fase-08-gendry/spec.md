# Fase 08: Correção assistida por IA (Gendry) e abertura de PR pelo Raven

## Objetivo
Implementar o "Passo a passo do Gendry" e a "Abertura de pull request pelo Three-Eyed Raven" da `solucao.md`. O Gendry:
- encontra as issues de correção;
- reserva a issue com exclusividade entre instâncias, por ref atômica no monorepo;
- marca a issue **Em andamento**;
- cria a branch a partir da base;
- obtém a alteração por IA, por CLI ou API (o padrão é Claude Code CLI);
- verifica a alteração e valida a candidata pelo Drogon, pela API interna;
- publica a branch;
- pede o PR ao Raven.

O Raven confere o commit, abre ou recupera o PR e devolve o número e a URL. O Gendry então marca a issue **Em revisão**.

## Dependências
- Fase 05: execução de candidatas.
- Fase 07: GitHub, A2A e entregas pendentes.
- Fase 03: CLI simulado, fornecedor de IA simulado e PR #100.

## Cenários cobertos
CO-01 a CO-10, MO-07, MO-08 e IN-01.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F08-E01 | Leitura da issue: extrai o bloco YAML de "Dados da falha" e valida os campos obrigatórios | `src/agents/gendry/lib/issue.mh` |
| F08-E02 | Reservas por refs: criar, renovar, assumir por CAS, conferir a posse e liberar | `src/agents/common/reservations.mh` |
| F08-E03 | Integração de IA: agentes CLI (claude, codex e copilot) e API (Anthropic e OpenAI), com patch em arquivo | `src/agents/common/ai.mh` |
| F08-E04 | Fluxo de correção: branch, IA, verificações, candidata, validação, commit, push e pedido de PR | `src/agents/gendry/lib/fix.mh` |
| F08-E05 | Loop do Gendry | `src/agents/gendry/gendry.mh` |
| F08-E06 | Cliente GitHub, partes de PR e refs de branch | `src/agents/common/github.mh` |
| F08-E07 | Skill do Raven para o Gendry | `src/agents/raven/a2a-gendry/OpenPullRequest.mh` |
| F08-E08 | Serviços `gendry` (duas instâncias para CO-02), `raven-a2a-gendry` e `fake-ai-provider` no E2E | `src/tests/e2e/compose.test.yml` |
| F08-E09 | Testes MHL e cenários E2E | `src/agents/gendry/tests/*.test.mh`, `src/tests/e2e/fix.test.mh` |

## Tarefas
- [x] **F08-T01** Escrever o leitor da issue:
  - extrai o bloco entre ```` ```yaml ```` e ```` ``` ```` da seção `## Failure data`;
  - interpreta as linhas `key: value` (o MHL não tem parser YAML);
  - os campos obrigatórios são `automation_id`, `execution_id`, `executed_version` e `failure_code`;
  - devolve `{ok, data, problem}` com o problema `AUTOMATION_ID_MISSING`, `AUTOMATION_UNKNOWN` (fora do catálogo) ou `FIELD_MISSING:<name>`. (F08-E01)
- [x] **F08-T02** Escrever as reservas, conforme o plano:
  - **criar:** `git push --force-with-lease=refs/dracarys/reservations/issue-<n>: origin <commit-json>:<ref>`;
  - **conteúdo:** `commit-tree` da árvore vazia com `{instance, reserved_at, renewed_at, state, pr?}`;
  - **renovar e assumir:** compare-and-swap;
  - **conferir a posse:** ler a ref remota e comparar a instância;
  - **liberar:** apagar a ref, por compare-and-swap.
  - A identidade é `DRACARYS_INSTANCE_ID`.
  - A reserva expira em `GENDRY_RESERVATION_TTL` (padrão `30m`), contada desde `renewed_at`. Uma reserva `in_review`, com o PR aberto, não expira.
  - Vencida a reserva, outra instância a assume por compare-and-swap. O dono antigo confere a posse antes do push e antes de pedir o PR, e desiste se a perdeu (decisão do usuário de 2026-12-07). (F08-E02)
- [x] **F08-T03** Escrever a integração de IA:
  - um agente por CLI, com `cwd` vindo de input, `timeout` vindo de env e `retry: { max_attempts: 1 }`, sem `"timeout"` em `retry_on`. As tentativas são contadas no SQLite. Argumentos confirmados na Fase 00 (F00-T13):
    - Claude Code: `claude -p "<instruction>" --permission-mode acceptEdits --output-format text`, com credencial em `ANTHROPIC_API_KEY`;
    - Codex: `codex exec --sandbox workspace-write --ephemeral -o <response-file> "<instruction>"`, com `CODEX_API_KEY`;
    - Copilot: `copilot -p "<instruction>" --allow-all-tools --no-ask-user -s`, com `COPILOT_GITHUB_TOKEN`.
  - O Claude Code escreve as falhas de autenticação em **stdout**, com saída 1: a classificação lê o `partial stdout:` do erro do agente, não só o stderr.
  - O CLI não recebe as credenciais do Gendry: o agente declara `env_remove:` com a lista de credenciais do `Shell`, menos a chave do fornecedor escolhido (`ANTHROPIC_API_KEY`, `CODEX_API_KEY` ou `COPILOT_GITHUB_TOKEN`). O token do GitHub fica fora (F00-T05, revisto com o MHL 3.1.0).
  - O modo API usa `http.post` com o contexto da issue e dos arquivos da automação. A resposta exige um diff unificado, que é gravado em arquivo e aplicado com `git apply`.
  - Os prompts são `prompt` declarados e testados, com os dados delimitados.
  - Uma falha do fornecedor é classificada por status HTTP ou por código de saída. (F08-E03)
- [x] **F08-T04** Escrever o fluxo de correção, com cada etapa registrada em `fix_attempt`:
  1. Ler a issue.
  2. Tratar os dados insuficientes e a habilitação nesta ordem (decisão do usuário de 2026-12-07 sobre a #45):
     - `AUTOMATION_ID_MISSING` ou `AUTOMATION_UNKNOWN`: dados insuficientes, tratados por qualquer instância, antes da habilitação;
     - automação fora de `GENDRY_ENABLED_AUTOMATIONS`: ignorar sem reserva nem mudança de estado (CO-04);
     - `FIELD_MISSING:<name>`: dados insuficientes, tratados só pelas instâncias que habilitam a automação.
  3. Com dados insuficientes, registrar o problema localmente e comentar na issue uma vez por versão do corpo, sem reserva, sem label e sem editar código. O comentário leva um marcador com a versão do corpo, e o Gendry procura o marcador antes de comentar, para que várias instâncias não repitam o comentário. Se o corpo mudar, reavaliar a issue na volta seguinte (CO-05; decisão do usuário de 2026-12-07).
  4. Reservar a issue. Se não conseguir, ou se a issue já estiver Em revisão, passar para a próxima.
  5. Aplicar a label `dracarys:in-progress` e registrar a tentativa.
  6. Clonar ou atualizar a cópia do Gendry e criar a branch `fix/<n>-<automation>` a partir de `GENDRY_BASE_BRANCH`.
  7. Chamar a IA.
  8. Conferir que houve alteração e rodar `dotnet build` do projeto.
  9. Criar o commit local e exportar `candidates/<id>.tar` com `git archive` do commit inteiro, que traz o índice `dracarys.json`: o Drogon acha a automação e o perfil da validação pelo índice da candidata.
  10. Chamar `POST /v1/internal/validations` com o perfil da automação e os parâmetros da issue e consultar até um estado terminal.
  11. Se a validação passar, conferir a posse da reserva, fazer push (com credential helper) e registrar a entrega `OpenPullRequest` com a issue, as branches, o commit e as evidências.
  12. Se a resposta for `opened`, atualizar a reserva para `in_review`, com o PR, aplicar `dracarys:in-review` e remover `dracarys:in-progress`.
  13. Se a resposta for `revalidate`, voltar à etapa 10.

  (F08-E04)
- [x] **F08-T05** Implementar a política de falhas da IA (CO-09; decisão do usuário de 2026-12-07):
  - **Falha de credencial:** HTTP 401 ou 403 no modo API, ou um CLI que reporta falha de autenticação.
    - Não se repete: conta uma tentativa.
    - O Gendry libera a reserva e tira `dracarys:in-progress`, e a issue volta à fila.
    - A instância para de pegar issues até reiniciar, como a entrega A2A segura um 401.
  - **Falha da correção:** qualquer outra.
    - As respostas HTTP repetíveis vêm de `GENDRY_AI_RETRY_HTTP` (padrão `503`). Um CLI que sai com erro ou estoura o timeout também se repete.
    - Ao esgotar `GENDRY_MAX_ATTEMPTS`, ou numa falha que não se repete (patch que não aplica, build que falha), o Gendry:
      - comenta a causa na issue;
      - aplica `dracarys:fix-failed` e tira `dracarys:in-progress`;
      - libera a reserva;
      - não abre PR.
    - O Gendry ignora as issues com `dracarys:fix-failed` até um humano tirar a label.
  - **Reserva perdida:** a tentativa que outra instância encerrou ao assumir a reserva, antes da etapa de encerramento, não conta para `GENDRY_MAX_ATTEMPTS`. Perder a reserva não é falha da correção (decisão do usuário de 2026-12-07). (F08-E04)
- [x] **F08-T06** Escrever o loop do Gendry:
  - lista as issues abertas com `dracarys:fix`, sem `dracarys:in-review` e sem `dracarys:fix-failed`;
  - processa uma issue por vez em cada processo;
  - `GENDRY_MAX_CONCURRENT` define quantos processos workers a instância sobe;
  - renova, a cada `GENDRY_RESERVATION_TTL`/3, as reservas das tentativas vivas da instância, pelo loop principal, que não fica preso na correção;
  - depois de uma falha de credencial, não pega issue nova até reiniciar (F08-T05);
  - na partida, retoma as tentativas em andamento da própria instância;
  - processa as entregas pendentes. (F08-E05)
- [x] **F08-T07** Escrever `OpenPullRequest`. A entrada tipada é `notification_id`, `monorepo`, `issue_number`, `source_branch`, `target_branch`, `validated_commit`, `description` e `checks`. O fluxo:
  - conferir que a notificação veio do servidor do Gendry, o que vale como identidade;
  - conferir que `GET git/ref/heads/<source_branch>` é igual a `validated_commit`; se não for, devolver `{status: "revalidate"}` (MO-08);
  - procurar um PR aberto para o head; se não houver, criá-lo com o vínculo `#<issue>`, a descrição e as verificações;
  - se a criação devolver 422 "already exists", procurar o PR de novo (MO-07);
  - gravar e devolver `{status: "opened", number, url}`.

  Uma entrega repetida devolve a resposta registrada. Só o servidor `raven-a2a-gendry` publica essa skill, com o token do Raven, que tem permissão de PR. (F08-E07)
- [x] **F08-T08** Configurar o E2E:
  - `gendry-a` e `gendry-b`, com `DRACARYS_INSTANCE_ID` diferentes;
  - `raven-a2a-gendry`;
  - FakeAiProvider;
  - o CLI simulado como `GENDRY_AI_PROVIDER`, com o comando de teste;
  - `GENDRY_API_URL` apontando para a API pelo nome do serviço. (F08-E08)
- [x] **F08-T09** Escrever os testes MHL (leitor da issue nos casos #42, #44 e #45; conteúdo da reserva; interpretação das respostas de IA; montagem do pedido de PR) e os cenários E2E listados nos critérios. (F08-E09)
- [x] **F08-T10** Fechar na `solucao.md` os pontos em aberto resolvidos e registrar como provisórios os que dependem do usuário:
  - campos obrigatórios da issue;
  - tratamento de dados insuficientes;
  - branch base;
  - verificações exigidas;
  - representação dos estados como labels;
  - política de recuperação de reservas.

## Resultado esperado
Uma falha corrigível percorre o fluxo inteiro sem intervenção: issue, reserva, Em andamento, correção, validação pela candidata, push, PR aberto pelo Raven, Em revisão. Há sempre um único responsável por issue e um único PR por candidata, mesmo com instâncias concorrentes, perda de confirmação ou reinícios.

## Critérios de aceite
- **F08-CA01 (CO-01)**
  - Dada a issue #42 padronizada de `extract-orders`, habilitada, e o CLI simulado (`cli-success`),
  - quando o Gendry processa a issue,
  - então:
    - a label Em andamento é aplicada antes da primeira edição;
    - a branch `fix/42-extract-orders` é publicada com o diff de `Selectors.cs`;
    - o Raven abre o PR #100, que referencia #42 e inclui os resultados das verificações;
    - a issue passa a Em revisão depois da confirmação.
- **F08-CA02 (CO-02)**
  - Dados `gendry-a` e `gendry-b` disputando a #42 ao mesmo tempo,
  - quando ambos tentam reservar,
  - então exatamente um recebe a reserva, e só ele altera o código e pede o PR.
- **F08-CA03 (CO-03)**
  - Dada a #46 Em revisão, com o PR #101 vinculado,
  - quando o Gendry encontra a issue de novo,
  - então ela continua Em revisão, com o PR #101 como único PR.
- **F08-CA04 (CO-04)**
  - Dada a #43 de `extract-orders-audit`, fora do conjunto habilitado,
  - quando o Gendry lê a issue,
  - então não há reserva, mudança de label nem PR.
- **F08-CA05 (CO-05)**
  - Dadas a #44 (sem `automation_id`) e a #45 (`unknown-automation`),
  - quando o Gendry interpreta o corpo,
  - então identifica `AUTOMATION_ID_MISSING` e `AUTOMATION_UNKNOWN` antes de qualquer edição de código.
- **F08-CA06 (CO-06)**
  - Dada a candidata `candidate-42-01` e o `changed-layout`,
  - quando o Gendry solicita a validação com o perfil indicado,
  - então o Drogon executa a candidata com esse perfil (`origin: validation`, `executed_version: candidate-42-01`, `status: succeeded`, dois pedidos), e o resultado entra no pedido de PR.
  - A candidata também passa com `original-layout`. O Gendry valida só com a aplicação-alvo como ela está, então o próprio teste pede essa validação pela API interna (decisão do usuário de 2026-12-07).
- **F08-CA07 (CO-07)**
  - Dado o modo CLI com o CLI simulado,
  - quando o Gendry o chama,
  - então o subprocesso recebe o diretório da branch da issue como `cwd`, e a verificação fica registrada.
- **F08-CA08 (CO-08)**
  - Dado o modo API com o FakeAiProvider em `api-success`,
  - quando o Gendry solicita a proposta,
  - então aplica o diff à branch, valida, publica e pede o PR.
- **F08-CA09 (CO-09)**
  - Dado o fornecedor `invalid-key`,
  - quando o Gendry tenta,
  - então registra a falha de autenticação em uma tentativa, e nenhum PR é aberto.
  - Com `unavailable`, registra duas tentativas e nenhum PR, e a reserva segue a política de F08-T05.
- **F08-CA10 (CO-10)**
  - Dada a #47 reservada por `fixer-a`, interrompido antes da confirmação do PR,
  - quando `fixer-b` tenta assumir antes e depois da expiração,
  - então antes não obtém a reserva, depois assume por compare-and-swap e passa a ser o único responsável ativo.
  - Um `fixer-a` que volte não consegue fazer push nem pedir o PR.
- **F08-CA11 (MO-07)**
  - Dado o PR #100 aberto pelo Raven, com a confirmação perdida,
  - quando o Gendry reenvia com o mesmo `notification_id`,
  - então recebe o número 100 e a URL, existe um único PR para a candidata e a issue passa a Em revisão.
- **F08-CA12 (MO-08)**
  - Dada a branch publicada apontando para um commit diferente do informado,
  - quando o Raven processa o pedido,
  - então responde `revalidate`, nenhum PR é aberto e a issue continua Em andamento.
- **F08-CA13 (IN-01)**
  - Dada uma automação sincronizada, com falha corrigível reproduzível e o Gendry configurado,
  - quando Operações inicia a execução pelo fluxo normal,
  - então o resultado no SQLite, a issue e o PR são rastreáveis à mesma falha (`execution_id` no corpo da issue e `#42` no PR), e o autor do PR é a credencial do Raven.

## Verificação
```sh
mhl lint src/agents && mhl test src/agents
docker compose -f src/tests/e2e/compose.test.yml up -d --build
mhl test src/tests/e2e/fix.test.mh
```
Homologação opcional com um CLI real: `GENDRY_AI_PROVIDER=claude` contra uma cópia do monorepo de teste, com credencial de teste.

## Fora do escopo e pendências
- A integração dos PRs, que é humana.
- A homologação com credenciais reais de cada fornecedor e com tokens reais do GitHub (IN-06).
