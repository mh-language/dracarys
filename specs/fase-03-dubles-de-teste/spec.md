# Fase 03: Dublês de teste e monorepo de teste

## Objetivo
Construir o ambiente de teste reproduzível que `doc/fixtures-de-teste.md` descreve:
- um GitHub simulado, com API REST e git por HTTP, falhas injetáveis e tokens com escopo;
- a aplicação-alvo simulada, com os comportamentos `layout-original`, `layout-alterado`, `indisponivel`, `lenta-controlada` e `timeout-persistente`;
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
| F03-E01 | GitHub simulado (C#) | `src/testes/GitHubSimulado/` |
| F03-E02 | Aplicação-alvo simulada (C#) | `src/testes/AplicacaoSimulada/` |
| F03-E03 | Fornecedor de IA simulado (C#), com respostas no formato das APIs da Anthropic e da OpenAI | `src/testes/FornecedorIaSimulado/` |
| F03-E04 | Monorepo de teste: automações, perfis e manifestos | `src/testes/monorepo-teste/` |
| F03-E05 | Construtor do monorepo de teste (MHL): repositório bare com A em `main`, B disponível e SHAs gravados | `src/testes/monorepo-teste/construir.mh` |
| F03-E06 | CLI de IA simulado (MHL) | `src/testes/ia-dubles/cli-simulado.mh` |
| F03-E07 | Testes dos dublês | `src/testes/Dracarys.Testes.Dubles.Tests/` |
| F03-E08 | Dockerfiles dos dublês, usados no E2E | `src/testes/*/Dockerfile` |

## Tarefas
- [ ] **F03-T01** Escrever o contrato da automação em `src/testes/monorepo-teste/CONTRATO-AUTOMACAO.md`, que vale também para as automações reais:
  - `dracarys.json` declara `id`, `tipo` (`console` ou `winforms`), `perfil`, `projeto`, `argumentos` e `resultado`;
  - a execução recebe `--dracarys-parametros <arquivo.json> --dracarys-resultado <arquivo.json>`;
  - o resultado tem `resumo`, `dados` e `falha {codigo, mensagem}`;
  - o código de saída é `0` em caso de sucesso.

  Os perfis em `perfis/<id>.json` declaram `so`, `versao_so`, `arquitetura`, `runtime`, `sdk`, `ferramenta_compilacao`, `requer_desktop` e `dependencias`. (F03-E04)
- [ ] **F03-T02** Escrever a automação `extrair-pedidos` (Console, `net8.0`) com `Seletores.cs` idêntico ao da fixture na versão A:
  - lê `data_referencia`;
  - lê a URL da aplicação em `DRACARYS_ALVO_URL`;
  - procura a tabela pelo seletor;
  - ordena por `pedido_id` e soma `valor_centavos`.

  As falhas são `ELEMENTO_AUSENTE` (saída 2), `APLICACAO_INDISPONIVEL` (HTTP 503) e `TIMEOUT_ALVO`. Escrever também `extrair-pedidos-auditoria`, com a mesma lógica, e `extrair-pedidos-winforms` (`net48`, x86), que só compila no Windows e é usada na Fase 11. (F03-E04)
- [ ] **F03-T03** Escrever os perfis de teste:
  - `linux-dotnet8-x64` e `linux-dotnet8-arm64`, este para execução nativa em Apple Silicon;
  - `windows-dotnet8-x64`;
  - `windows-dotnet-framework-48-x86`;
  - `linux-dotnet10-x64`, para IN-07. (F03-E04)
- [ ] **F03-T04** Escrever `construir.mh`, que cria em um diretório informado:
  - um repositório bare;
  - o commit **A** em `main`;
  - o commit **B** (o patch de `Seletores.cs` da fixture) em `refs/heads/fixture-b`.

  Ele grava `fixture.json` com os SHAs de A e B e aceita variantes: duas automações .NET Framework elegíveis e uma dependência incompatível, para a Fase 09. (F03-E05)
- [ ] **F03-T05** Escrever a AplicacaoSimulada:
  - `GET /pedidos?data=` devolve a tabela HTML com os dados da fixture, com `id="pedidos"` ou `id="pedidos-v2"`.
  - O controle fica em `/_controle`:
    - `POST layout {original|alterado}`;
    - `POST modo {normal|indisponivel|lenta-controlada|timeout-persistente}`;
    - `POST barreira/liberar`;
    - `GET barreira` (`{recebeu_primeira: bool}`);
    - `POST reiniciar`.
  - `timeout-persistente` segura a resposta por mais tempo que um valor configurável. (F03-E02)
- [ ] **F03-T06** Escrever o GitHubSimulado com a API REST mínima usada pelos agentes, todos os endpoints sob `/repos/{dono}/{repo}`:
  - issues: criar, listar por label e estado, obter e editar labels e comentários;
  - labels;
  - pulls: criar, devolvendo 422 "A pull request already exists" para o mesmo head e base abertos, e listar por `head`;
  - `git/ref/heads/{branch}`;
  - releases: criar, obter por tag e listar.

  O primeiro número de PR é configurável (padrão `100`) e o próximo número de issue também (padrão `42`). (F03-E01)
- [ ] **F03-T07** Servir no GitHubSimulado o git smart-HTTP por `git http-backend`, como CGI, sobre os repositórios bare criados pelo construtor: clone, fetch, push e refs personalizadas `refs/dracarys/*`. (F03-E01)
- [ ] **F03-T08** Acrescentar ao GitHubSimulado:
  - **tokens com escopo**, por exemplo `token-drogon` com `issues`, `token-raven` com `contents:read` e `pulls`, `token-gendry` com `issues` e `contents:write` e `token-samwell` com `contents:write` e `releases`. Uma operação fora do escopo devolve 403;
  - **injeção de falhas** em `/_controle/falhas`: as próximas N chamadas de `git-upload-pack`, `git-receive-pack` ou de um endpoint REST devolvem 503 ou atraso;
  - **inspeção** em `/_controle/estado` (issues, labels, PRs, releases e refs) e **reinício** em `/_controle/reiniciar`. (F03-E01)
- [ ] **F03-T09** Escrever o FornecedorIaSimulado:
  - `POST /v1/messages` (formato Anthropic) e `POST /v1/responses` (formato OpenAI) devolvem o patch da fixture com o resumo "Aceitar os dois seletores";
  - o controle de modo fica em `/_controle/modo {api-sucesso|chave-invalida|indisponivel}`, que devolve 200, 401 ou 503;
  - o simulado conta as chamadas recebidas. (F03-E03)
- [ ] **F03-T10** Escrever `cli-simulado.mh`, que recebe o diretório de trabalho, aplica o patch da fixture com `git apply` e sai com 0. A variante de falha sai com código não-zero e uma mensagem. (F03-E06)
- [ ] **F03-T11** Escrever os Dockerfiles dos três dublês C#. O GitHubSimulado inclui `git` e `git-http-backend`. (F03-E08)
- [ ] **F03-T12** Escrever os testes dos dublês e das automações, listados em "Critérios de aceite". (F03-E07)

## Resultado esperado
Um teste consegue montar do zero:
- o monorepo com A e B;
- o GitHub simulado com git por HTTP e falhas injetáveis;
- a aplicação-alvo em qualquer modo da fixture;
- o fornecedor de IA em qualquer modo.

As automações de referência produzem exatamente os resultados de `fixtures-de-teste.md`.

## Critérios de aceite
- **F03-CA01**
  - Dada a AplicacaoSimulada em `layout-original`,
  - quando a automação A roda com `data_referencia=2026-12-03`,
  - então o resultado traz `dados = {pedido_ids: ["P-1001","P-1002"], total_pedidos: 2, valor_total_centavos: 20000}` e a saída 0.
  - Com `2026-12-02`, o resultado traz `["P-1003"]`, 1 e 4000.
- **F03-CA02**
  - Dado o `layout-alterado`,
  - quando A roda,
  - então a saída é 2 com `falha.codigo = ELEMENTO_AUSENTE`, e B extrai os pedidos nos dois layouts.
- **F03-CA03**
  - Dado o modo `indisponivel`,
  - quando A roda,
  - então a falha é `APLICACAO_INDISPONIVEL`.
- **F03-CA04**
  - Dado o modo `lenta-controlada`,
  - quando chega a primeira solicitação,
  - então `GET /_controle/barreira` informa `recebeu_primeira: true`, e a resposta só sai depois de `barreira/liberar`.
- **F03-CA05**
  - Dado o repositório bare criado pelo construtor e servido pelo GitHubSimulado,
  - quando se faz `git clone`, `fetch` e `push` de `refs/dracarys/teste` por HTTP,
  - então tudo funciona, e `fixture.json` traz os SHAs de A e B.
- **F03-CA06**
  - Dados dois pushes simultâneos criando a mesma ref com `--force-with-lease=<ref>:`,
  - quando correm pelo GitHubSimulado,
  - então exatamente um vence.
- **F03-CA07**
  - Dado um PR aberto para o head `corrigir/42-extrair-pedidos`,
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
  - Dado o FornecedorIaSimulado em `api-sucesso`, `chave-invalida` e `indisponivel`,
  - quando chamado,
  - então devolve 200 com o patch, 401 e 503, respectivamente.
- **F03-CA11**
  - Dado `cli-simulado.mh` apontado para uma cópia de A,
  - quando executado,
  - então `Seletores.cs` passa a aceitar `pedidos` e `pedidos-v2`, e a saída é 0.

## Verificação
```sh
dotnet test src/Dracarys.slnx --filter "FullyQualifiedName~Dracarys.Testes"
mhl run src/testes/monorepo-teste/construir.mh --input destino=/tmp/dracarys-monorepo-teste
mhl test src/testes/ia-dubles
```

## Fora do escopo e pendências
- A automação Windows Forms e a tela de teste Windows Forms são compiladas e homologadas na Fase 11.
- O .NET 8 está fora do suporte desde 10/11/2026 (`solucao.md`). As fixtures pedem perfis `dotnet8`, então eles são mantidos só para teste.
