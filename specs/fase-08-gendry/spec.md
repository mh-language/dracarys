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
| F08-E01 | Leitura da issue: extrai o bloco YAML de "Dados da falha" e valida os campos obrigatórios | `src/agentes/gendry/issue.mh` |
| F08-E02 | Reservas por refs: criar, renovar, assumir por CAS, conferir a posse e liberar | `src/agentes/comum/reservas.mh` |
| F08-E03 | Integração de IA: agentes CLI (claude, codex e copilot) e API (Anthropic e OpenAI), com patch em arquivo | `src/agentes/comum/ia.mh` |
| F08-E04 | Fluxo de correção: branch, IA, verificações, candidata, validação, commit, push e pedido de PR | `src/agentes/gendry/correcao.mh` |
| F08-E05 | Loop do Gendry | `src/agentes/gendry/gendry.mh` |
| F08-E06 | Cliente GitHub, partes de PR e refs de branch | `src/agentes/comum/github.mh` |
| F08-E07 | Skill do Raven para o Gendry | `src/agentes/raven/a2a-gendry/AbrirPullRequest.mh` |
| F08-E08 | Serviços `gendry` (duas instâncias para CO-02), `raven-a2a-gendry` e `fornecedoriasimulado` no E2E | `src/testes/e2e/compose.teste.yml` |
| F08-E09 | Testes MHL e cenários E2E | `src/agentes/gendry/*.test.mh`, `src/testes/e2e/correcao.test.mh` |

## Tarefas
- [ ] **F08-T01** Escrever o leitor da issue:
  - extrai o bloco entre ```` ```yaml ```` e ```` ``` ```` da seção `## Dados da falha`;
  - interpreta as linhas `chave: valor` (o MHL não tem parser YAML);
  - os campos obrigatórios são `automacao_id`, `execucao_id`, `versao_executada` e `codigo_falha`;
  - devolve `{ok, dados, problema}` com o problema `AUTOMACAO_AUSENTE`, `AUTOMACAO_INEXISTENTE` (fora do catálogo) ou `CAMPO_AUSENTE:<nome>`. (F08-E01)
- [ ] **F08-T02** Escrever as reservas, conforme o plano:
  - **criar:** `git push --force-with-lease=refs/dracarys/reservas/issue-<n>: origin <commit-json>:<ref>`;
  - **conteúdo:** `commit-tree` da árvore vazia com `{instancia, reservada_em, renovada_em, estado, pr?}`;
  - **renovar e assumir:** compare-and-swap;
  - **conferir a posse:** ler a ref remota e comparar a instância;
  - **liberar:** apagar a ref, por compare-and-swap.
  - A identidade é `DRACARYS_INSTANCIA_ID`.
  - A reserva expira em `GENDRY_RESERVA_EXPIRACAO` (padrão `30m`), contada desde `renovada_em`. (F08-E02)
- [ ] **F08-T03** Escrever a integração de IA:
  - um agente por CLI, com `cwd` vindo de input, `timeout` vindo de env e `retry: { max_attempts: 1 }`, sem `"timeout"` em `retry_on`. As tentativas são contadas no SQLite. Argumentos confirmados na Fase 00 (F00-T13):
    - Claude Code: `claude -p "<instrução>" --permission-mode acceptEdits --output-format text`, com credencial em `ANTHROPIC_API_KEY`;
    - Codex: `codex exec --sandbox workspace-write --ephemeral -o <arquivo-resposta> "<instrução>"`, com `CODEX_API_KEY`;
    - Copilot: `copilot -p "<instrução>" --allow-all-tools --no-ask-user -s`, com `COPILOT_GITHUB_TOKEN`.
  - O Claude Code escreve as falhas de autenticação em **stdout**, com saída 1: a classificação lê o `partial stdout:` do erro do agente, não só o stderr.
  - O CLI herda o ambiente do Gendry, inclusive o token do GitHub. É risco aceito pelo usuário (F00-T05).
  - O modo API usa `http.post` com o contexto da issue e dos arquivos da automação. A resposta exige um diff unificado, que é gravado em arquivo e aplicado com `git apply`.
  - Os prompts são `prompt` declarados e testados, com os dados delimitados.
  - Uma falha do fornecedor é classificada por status HTTP ou por código de saída. (F08-E03)
- [ ] **F08-T04** Escrever o fluxo de correção, com cada etapa registrada em `tentativa_correcao`:
  1. Ler a issue.
  2. Se a automação não estiver habilitada em `GENDRY_AUTOMACOES_HABILITADAS`, ignorar sem reserva nem mudança de estado (CO-04).
  3. Se os dados forem insuficientes, registrar o problema localmente e comentar na issue, sem editar código (CO-05; a regra definitiva está em aberto).
  4. Reservar a issue. Se não conseguir, ou se a issue já estiver Em revisão, passar para a próxima.
  5. Aplicar a label `dracarys:em-andamento` e registrar a tentativa.
  6. Clonar ou atualizar a cópia do Gendry e criar a branch `corrigir/<n>-<automacao>` a partir de `GENDRY_BRANCH_BASE`.
  7. Chamar a IA.
  8. Conferir que houve alteração e rodar `dotnet build` do projeto.
  9. Criar o commit local e exportar `candidatas/<id>.tar` com `git archive`.
  10. Chamar `POST /v1/interno/validacoes` com o perfil da automação e os parâmetros da issue e consultar até um estado terminal.
  11. Se a validação passar, conferir a posse da reserva, fazer push (com credential helper) e registrar a entrega `AbrirPullRequest` com a issue, as branches, o commit e as evidências.
  12. Se a resposta for `aberto`, atualizar a reserva para `em_revisao`, com o PR, aplicar `dracarys:em-revisao` e remover `dracarys:em-andamento`.
  13. Se a resposta for `revalidar`, voltar à etapa 10.

  (F08-E04)
- [ ] **F08-T05** Definir a política de falhas da IA e documentá-la como decisão provisória (CO-09):
  - as respostas HTTP repetíveis vêm de `GENDRY_IA_REPETIR_HTTP` (padrão `503`);
  - um 401 não se repete;
  - ao esgotar `GENDRY_MAX_TENTATIVAS`:
    - comentar a causa na issue;
    - aplicar `dracarys:correcao-falhou`;
    - liberar a reserva;
    - não abrir PR. (F08-E04)
- [ ] **F08-T06** Escrever o loop do Gendry:
  - lista as issues abertas com `dracarys:correcao` e sem `dracarys:em-revisao`;
  - processa uma issue por vez em cada processo;
  - `GENDRY_LIMITE_SIMULTANEAS` define quantos processos workers a instância sobe;
  - renova a reserva durante a correção;
  - na partida, retoma as tentativas em andamento da própria instância;
  - processa as entregas pendentes. (F08-E05)
- [ ] **F08-T07** Escrever `AbrirPullRequest`. A entrada tipada é `id_notificacao`, `monorepo`, `issue_numero`, `branch_origem`, `branch_destino`, `commit_validado`, `descricao` e `verificacoes`. O fluxo:
  - conferir que a notificação veio do servidor do Gendry, o que vale como identidade;
  - conferir que `GET git/ref/heads/<branch_origem>` é igual a `commit_validado`; se não for, devolver `{status: "revalidar"}` (MO-08);
  - procurar um PR aberto para o head; se não houver, criá-lo com o vínculo `#<issue>`, a descrição e as verificações;
  - se a criação devolver 422 "already exists", procurar o PR de novo (MO-07);
  - gravar e devolver `{status: "aberto", numero, url}`.

  Uma entrega repetida devolve a resposta registrada. Só o servidor `raven-a2a-gendry` publica essa skill, com o token do Raven, que tem permissão de PR. (F08-E07)
- [ ] **F08-T08** Configurar o E2E:
  - `gendry-a` e `gendry-b`, com `DRACARYS_INSTANCIA_ID` diferentes;
  - `raven-a2a-gendry`;
  - FornecedorIaSimulado;
  - o CLI simulado como `GENDRY_IA_FORNECEDOR`, com o comando de teste;
  - `GENDRY_API_URL` apontando para a API pelo nome do serviço. (F08-E08)
- [ ] **F08-T09** Escrever os testes MHL (leitor da issue nos casos #42, #44 e #45; conteúdo da reserva; interpretação das respostas de IA; montagem do pedido de PR) e os cenários E2E listados nos critérios. (F08-E09)
- [ ] **F08-T10** Fechar na `solucao.md` os pontos em aberto resolvidos e registrar como provisórios os que dependem do usuário:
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
  - Dada a issue #42 padronizada de `extrair-pedidos`, habilitada, e o CLI simulado (`cli-sucesso`),
  - quando o Gendry processa a issue,
  - então:
    - a label Em andamento é aplicada antes da primeira edição;
    - a branch `corrigir/42-extrair-pedidos` é publicada com o diff de `Seletores.cs`;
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
  - Dada a #43 de `extrair-pedidos-auditoria`, fora do conjunto habilitado,
  - quando o Gendry lê a issue,
  - então não há reserva, mudança de label nem PR.
- **F08-CA05 (CO-05)**
  - Dadas a #44 (sem `automacao_id`) e a #45 (`automacao-inexistente`),
  - quando o Gendry interpreta o corpo,
  - então identifica `AUTOMACAO_AUSENTE` e `AUTOMACAO_INEXISTENTE` antes de qualquer edição de código.
- **F08-CA06 (CO-06)**
  - Dada a candidata `candidata-42-01` e o `layout-alterado`,
  - quando o Gendry solicita a validação com o perfil indicado,
  - então o Drogon executa a candidata com esse perfil (`origem: validacao`, `versao_executada: candidata-42-01`, `status: concluida`, dois pedidos), e o resultado entra no pedido de PR.
- **F08-CA07 (CO-07)**
  - Dado o modo CLI com o CLI simulado,
  - quando o Gendry o chama,
  - então o subprocesso recebe o diretório da branch da issue como `cwd`, e a verificação fica registrada.
- **F08-CA08 (CO-08)**
  - Dado o modo API com o FornecedorIaSimulado em `api-sucesso`,
  - quando o Gendry solicita a proposta,
  - então aplica o diff à branch, valida, publica e pede o PR.
- **F08-CA09 (CO-09)**
  - Dado o fornecedor `chave-invalida`,
  - quando o Gendry tenta,
  - então registra a falha de autenticação em uma tentativa, e nenhum PR é aberto.
  - Com `indisponivel`, registra duas tentativas e nenhum PR, e a reserva segue a política de F08-T05.
- **F08-CA10 (CO-10)**
  - Dada a #47 reservada por `corretor-a`, interrompido antes da confirmação do PR,
  - quando `corretor-b` tenta assumir antes e depois da expiração,
  - então antes não obtém a reserva, depois assume por compare-and-swap e passa a ser o único responsável ativo.
  - Um `corretor-a` que volte não consegue fazer push nem pedir o PR.
- **F08-CA11 (MO-07)**
  - Dado o PR #100 aberto pelo Raven, com a confirmação perdida,
  - quando o Gendry reenvia com o mesmo `id_notificacao`,
  - então recebe o número 100 e a URL, existe um único PR para a candidata e a issue passa a Em revisão.
- **F08-CA12 (MO-08)**
  - Dada a branch publicada apontando para um commit diferente do informado,
  - quando o Raven processa o pedido,
  - então responde `revalidar`, nenhum PR é aberto e a issue continua Em andamento.
- **F08-CA13 (IN-01)**
  - Dada uma automação sincronizada, com falha corrigível reproduzível e o Gendry configurado,
  - quando Operações inicia a execução pelo fluxo normal,
  - então o resultado no SQLite, a issue e o PR são rastreáveis à mesma falha (`execucao_id` no corpo da issue e `#42` no PR), e o autor do PR é a credencial do Raven.

## Verificação
```sh
mhl lint src/agentes && mhl test src/agentes
docker compose -f src/testes/e2e/compose.teste.yml up -d --build
mhl test src/testes/e2e/correcao.test.mh
```
Homologação opcional com um CLI real: `GENDRY_IA_FORNECEDOR=claude` contra uma cópia do monorepo de teste, com credencial de teste.

## Fora do escopo e pendências
- A integração dos PRs, que é humana.
- A homologação com credenciais reais de cada fornecedor e com tokens reais do GitHub (IN-06).
