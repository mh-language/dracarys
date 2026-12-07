# Fase 03: Dublês de teste e monorepo de teste

## Objetivo
Construir o ambiente de teste reproduzível que `doc/fixtures-de-teste.md` descreve:
- um GitHub simulado, com API REST e git por HTTP, falhas injetáveis e tokens com escopo;
- a aplicação-alvo simulada, com os comportamentos `original-layout`, `changed-layout`, `unavailable`, `controlled-slow` e `persistent-timeout`;
- o fornecedor de IA simulado;
- o CLI de IA simulado;
- o monorepo de teste, com as automações de referência e os commits **A** e **B**.

Os dublês que precisam servir HTTP são escritos em C#, como ferramental de teste fora da regra "código próprio em MHL". Os demais são escritos em MHL.

## Dependências
Fase 01: `git.mh` e `shell.mh`, para o construtor do monorepo. Fase 02: a solução `src/Dracarys.slnx`.

## Cenários cobertos
Nenhum diretamente. As entregas são pré-condição dos cenários EX, MO, CO, MI e IN das Fases 04 a 09.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F03-E01 | GitHub simulado (C#) | `src/tests/FakeGitHub/` |
| F03-E02 | Aplicação-alvo simulada (C#) | `src/tests/FakeTargetApp/` |
| F03-E03 | Fornecedor de IA simulado (C#), com respostas no formato das APIs da Anthropic e da OpenAI | `src/tests/FakeAiProvider/` |
| F03-E04 | Monorepo de teste: automações, perfis e manifestos | `src/tests/test-monorepo/` |
| F03-E05 | Construtor do monorepo de teste (MHL): repositório bare com A em `main`, B disponível e SHAs gravados | `src/tests/test-monorepo/build.mh` |
| F03-E06 | CLI de IA simulado (MHL) | `src/tests/fake-ai/fake-cli.mh` |
| F03-E07 | Testes dos dublês | `src/tests/Dracarys.Fakes.Tests/` |
| F03-E08 | Dockerfiles dos dublês, usados no E2E | `src/tests/*/Dockerfile` |

## Tarefas
- [x] **F03-T01** Escrever o contrato da automação em `src/tests/test-monorepo/AUTOMATION-CONTRACT.md`, que vale também para as automações reais:
  - `dracarys.json` declara `id`, `kind` (`console` ou `winforms`), `profile`, `project`, `arguments` e `result`;
  - a execução recebe `--dracarys-parameters <file.json> --dracarys-result <file.json>`;
  - o resultado tem `summary`, `data` e `failure {code, message}`;
  - o código de saída é `0` em caso de sucesso.

  Os perfis em `profiles/<id>.json` declaram `os`, `os_version`, `architecture`, `runtime`, `sdk`, `build_tool`, `requires_desktop` e `dependencies`. (F03-E04)

  Em 2026-12-06, o contrato ganhou o índice `dracarys.json` na raiz do monorepo, que lista as automações e os perfis com os seus caminhos (decisão do usuário). O monorepo de teste tem o seu índice, com as três automações e os cinco perfis, e o `build.mh` reescreve o índice nas variantes que acrescentam automações.
- [x] **F03-T02** Escrever a automação `extract-orders` (Console, `net8.0`) com `Selectors.cs` idêntico ao da fixture na versão A:
  - lê `reference_date`;
  - lê a URL da aplicação em `DRACARYS_TARGET_URL`;
  - procura a tabela pelo seletor;
  - ordena por `order_id` e soma `amount_cents`.

  As falhas são `ELEMENT_NOT_FOUND` (saída 2), `APPLICATION_UNAVAILABLE` (HTTP 503) e `TARGET_TIMEOUT`. Escrever também `extract-orders-audit`, com a mesma lógica, e `extract-orders-winforms` (`net48`, x86), que aqui só é compilada, contra os reference assemblies do .NET Framework 4.8, e roda na Fase 11, no Windows. (F03-E04)
- [x] **F03-T03** Escrever os perfis de teste:
  - `linux-dotnet8-x64` e `linux-dotnet8-arm64`, este para execução nativa em Apple Silicon;
  - `windows-dotnet8-x64`;
  - `windows-dotnet-framework-48-x86`;
  - `linux-dotnet10-x64`, para IN-07. (F03-E04)
- [x] **F03-T04** Escrever `build.mh`, que cria em um diretório informado:
  - um repositório bare;
  - o commit **A** em `main`;
  - o commit **B** (o patch de `Selectors.cs` da fixture) em `refs/heads/fixture-b`.

  Ele grava `fixture.json` com os SHAs de A e B e aceita variantes: duas automações .NET Framework elegíveis e uma dependência incompatível, para a Fase 09. (F03-E05)
- [x] **F03-T05** Escrever a FakeTargetApp:
  - `GET /orders?date=` devolve a tabela HTML com os dados da fixture, com `id="orders"` ou `id="orders-v2"`.
  - O controle fica em `/_control`:
    - `POST layout {original|changed}`;
    - `POST mode {normal|unavailable|controlled-slow|persistent-timeout}`;
    - `POST barrier/release`;
    - `GET barrier` (`{received_first: bool}`);
    - `POST reset`.
  - `persistent-timeout` segura a resposta por mais tempo que um valor configurável. (F03-E02)
- [x] **F03-T06** Escrever o FakeGitHub com a API REST mínima usada pelos agentes, todos os endpoints sob `/repos/{owner}/{repo}`:
  - issues: criar, listar por label e estado, obter e editar labels e comentários;
  - labels;
  - pulls: criar, devolvendo 422 "A pull request already exists" para o mesmo head e base abertos, e listar por `head`;
  - `git/ref/heads/{branch}`;
  - releases: criar, obter por tag e listar.

  O primeiro número de PR é configurável (padrão `100`) e o próximo número de issue também (padrão `42`). (F03-E01)
- [x] **F03-T07** Servir no FakeGitHub o git smart-HTTP por `git http-backend`, como CGI, sobre os repositórios bare criados pelo construtor: clone, fetch, push e refs personalizadas `refs/dracarys/*`. (F03-E01)
- [x] **F03-T08** Acrescentar ao FakeGitHub:
  - **tokens com escopo**, por exemplo `token-drogon` com `issues`, `token-raven` com `contents:read` e `pulls`, `token-gendry` com `issues` e `contents:write` e `token-samwell` com `contents:write` e `releases`. Uma operação fora do escopo devolve 403;
  - **injeção de falhas** em `/_control/faults`: as próximas N chamadas de `git-upload-pack`, `git-receive-pack` ou de um endpoint REST devolvem 503 ou atraso;
  - **inspeção** em `/_control/state` (issues, labels, PRs, releases e refs) e **reinício** em `/_control/reset`. (F03-E01)
- [x] **F03-T09** Escrever o FakeAiProvider:
  - `POST /v1/messages` (formato Anthropic) e `POST /v1/responses` (formato OpenAI) devolvem o patch da fixture com o resumo "Accept both selectors";
  - o controle de modo fica em `/_control/mode {api-success|invalid-key|unavailable}`, que devolve 200, 401 ou 503;
  - o simulado conta as chamadas recebidas. (F03-E03)
- [x] **F03-T10** Escrever `fake-cli.mh`, que recebe o diretório de trabalho, aplica o patch da fixture com `git apply` e sai com 0. A variante de falha sai com código não-zero e uma mensagem. (F03-E06)
- [x] **F03-T11** Escrever os Dockerfiles dos três dublês C#. O FakeGitHub inclui `git` e `git-http-backend`. (F03-E08)
- [x] **F03-T12** Escrever os testes dos dublês e das automações, listados em "Critérios de aceite". (F03-E07)

## Resultado esperado
Um teste consegue montar do zero:
- o monorepo com A e B;
- o GitHub simulado com git por HTTP e falhas injetáveis;
- a aplicação-alvo em qualquer modo da fixture;
- o fornecedor de IA em qualquer modo.

As automações de referência produzem exatamente os resultados de `fixtures-de-teste.md`.

## Critérios de aceite
- **F03-CA01**
  - Dada a FakeTargetApp em `original-layout`,
  - quando a automação A roda com `reference_date=2026-12-03`,
  - então o resultado traz `data = {order_ids: ["P-1001","P-1002"], total_orders: 2, total_amount_cents: 20000}` e a saída 0.
  - Com `2026-12-02`, o resultado traz `["P-1003"]`, 1 e 4000.
- **F03-CA02**
  - Dado o `changed-layout`,
  - quando A roda,
  - então a saída é 2 com `failure.code = ELEMENT_NOT_FOUND`, e B extrai os pedidos nos dois layouts.
- **F03-CA03**
  - Dado o modo `unavailable`,
  - quando A roda,
  - então a falha é `APPLICATION_UNAVAILABLE`.
- **F03-CA04**
  - Dado o modo `controlled-slow`,
  - quando chega a primeira solicitação,
  - então `GET /_control/barrier` informa `received_first: true`, e a resposta só sai depois de `barrier/release`.
- **F03-CA05**
  - Dado o repositório bare criado pelo construtor e servido pelo FakeGitHub,
  - quando se faz `git clone`, `fetch` e `push` de `refs/dracarys/teste` por HTTP,
  - então tudo funciona, e `fixture.json` traz os SHAs de A e B.
- **F03-CA06**
  - Dados dois pushes simultâneos criando a mesma ref com `--force-with-lease=<ref>:`,
  - quando correm pelo FakeGitHub,
  - então exatamente um vence.
- **F03-CA07**
  - Dado um PR aberto para o head `fix/42-extract-orders`,
  - quando se cria outro PR para o mesmo head e base,
  - então a resposta é 422 "A pull request already exists".
  - O primeiro PR recebe o número 100.
- **F03-CA08**
  - Dado `token-drogon`,
  - quando se tenta criar um PR,
  - então a resposta é 403. Com `token-raven`, o PR é criado.
- **F03-CA09**
  - Dada uma falha injetada para as próximas 2 chamadas de `git-upload-pack`,
  - quando se faz `git fetch` três vezes,
  - então as duas primeiras falham e a terceira conclui.
- **F03-CA10**
  - Dado o FakeAiProvider em `api-success`, `invalid-key` e `unavailable`,
  - quando chamado,
  - então devolve 200 com o patch, 401 e 503, respectivamente.
- **F03-CA11**
  - Dado `fake-cli.mh` apontado para uma cópia de A,
  - quando executado,
  - então `Selectors.cs` passa a aceitar `orders` e `orders-v2`, e a saída é 0.

## Verificação
```sh
dotnet test src/Dracarys.slnx --filter "FullyQualifiedName~Dracarys.Fakes"
mhl run src/tests/test-monorepo/build.mh --input target=/tmp/dracarys-test-monorepo
mhl test src/tests/fake-ai
```

## Fora do escopo e pendências
- A automação Windows Forms e a tela de teste Windows Forms são compiladas e homologadas na Fase 11.
- O .NET 8 está fora do suporte desde 10/11/2026 (`solucao.md`). As fixtures pedem perfis `dotnet8`, então eles são mantidos só para teste.
