# Fase 13: Classificação pelo Three-Eyed Raven

## Objetivo
Entregar o primeiro escopo do Dracarys. O Three-Eyed Raven sincroniza o monorepo e classifica cada automação pendente de `automation/<id>/`. Ele gera o manifesto, os perfis novos e o índice `dracarys.json` e entrega tudo em um único pull request aberto por vez, conforme "Monorepo", "Contrato", "Regras de classificação" e "Pull request da classificação" da [`solucao.md`](../../doc/solucao.md) e "Classificação" do [`plano.md`](../plano.md).

## Dependências
A sincronização do Raven, com `raven/sync.mh`, `raven/lib/` e `common/`, o FakeGitHub e o construtor do monorepo de teste. Ela veio das fases 01, 03 e 04 do desenho anterior, arquivadas no backup, e estava verde em 2026-12-09 (linha "Redução de escopo" do `progresso.md`).

## Cenários cobertos
- MO-01, MO-02, MO-04 (as duas variantes), MO-05 e MO-06, como regressão.
- CL-01 a CL-13.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F13-E01 | `common/` e o apoio de testes só com o que o Raven usa | `src/agents/common/`, `src/agents/tests/` |
| F13-E02 | Contrato mínimo: regras, formatador e documento em inglês | `src/agents/common/automation-contract.mh`, `src/tests/test-monorepo/AUTOMATION-CONTRACT.md` |
| F13-E03 | Monorepo de teste com `automation/<id>/` e as automações da classificação | `src/tests/test-monorepo/` |
| F13-E04 | FakeGitHub e testes C# só com o que o Raven usa | `src/tests/FakeGitHub/`, `src/tests/Dracarys.Fakes.Tests/` |
| F13-E05 | Regras de classificação | `src/agents/raven/lib/classification.mh` |
| F13-E06 | Proposta: pendentes, arquivos gerados e impressão digital | `src/agents/raven/lib/proposal.mh` |
| F13-E07 | Commit, push e pull request da classificação | `src/agents/raven/lib/pull-request.mh` |
| F13-E08 | Registro dos ciclos de classificação e integração ao loop | `src/agents/raven/schema.sql`, `src/agents/raven/sync.mh`, `src/agents/raven/lib/sync-loop.mh` |
| F13-E09 | Testes MHL das regras, da proposta, da publicação e do loop | `src/agents/raven/tests/`, `src/agents/tests/` |
| F13-E10 | Cenários CL no E2E | `src/tests/e2e/classification.test.mh` |

## Tarefas
Os nomes novos de tool, tipo, tabela e coluna entram no [glossário](../../doc/glossario.md) antes de serem usados.

- [x] **F13-T01** (MHL) Aparar `common/` e o apoio de testes ao Raven. (F13-E01)
  - O `enum Agent` fica só com `Raven`. `Db.variable`, `db.test.mh` e `tests/fixtures/db-open.mh` perdem os outros agentes, e o cenário `switch` sai.
  - `CommonVariables.credential_names()` fica com `RAVEN_GITHUB_TOKEN`, `GITHUB_TOKEN` e `GH_TOKEN`. Os testes de `config`, `shell` e `variables` passam a usar os nomes do Raven.
  - `common/github.mh` perde a API de issues, junto com os testes e `tests/fixtures/github-issues.mh`.
  - Sai o que ficar sem uso depois da limpeza, como `MonorepoCopy`, `AutomationContract.locate`, `Git.materialize` e `common/tar.mh`. A busca por chamadas no código decide.
  - As variáveis que nenhum código lê saem da declaração, do `VARIABLES.md`, do `TestConfigs` e do glossário. Confira `DRACARYS_INSTANCE_ID` e `RAVEN_TIME_ZONE`.
  - Concluída quando `git grep -niE 'drogon|gendry|samwell' -- src/agents` não encontra nada e a verificação passa.
- [x] **F13-T02** (MHL) Contrato mínimo. Depende da F13-T01. (F13-E02)
  - **Regras.** O `AutomationContract` passa a seguir "Contrato" da `solucao.md`:
    - o manifesto com `id`, `kind`, `profile` e `project`;
    - o perfil com `os`, `architecture`, `runtime`, `build_tool` e `requires_desktop`;
    - o `id` da automação com `^[A-Za-z0-9][A-Za-z0-9._-]*$`;
    - os caminhos do índice `automation/<id>/dracarys.json` e `profiles/<perfil>.json`.
  - **Formatador.** Grava o índice, o manifesto e o perfil com recuo de dois espaços, os campos na ordem do contrato, as chaves do índice em ordem alfabética e uma quebra de linha final.
  - **Documento.** O `AUTOMATION-CONTRACT.md` é reescrito em inglês a partir da `solucao.md`.
  - **Testes.** Cada campo ausente, desconhecido ou fora dos valores. A saída do formatador para cada arquivo de "Automações da classificação" de `fixtures-de-teste.md`.
- [ ] **F13-T03** (MHL) Monorepo de teste. Depende da F13-T02. (F13-E03)
  - `src/tests/test-monorepo/` passa a ter as pastas de "Automações da classificação" de `fixtures-de-teste.md`, com `.csproj` e um `Program.cs` mínimo. Os projetos não precisam compilar.
  - A automação `classified` vem com `automation/classified/dracarys.json`, `profiles/windows-net48-x86-msbuild.json` e o `dracarys.json` da raiz. As automações de referência `automations/extract-orders*` saem.
  - O arquivo das versões A e B vai para `automation/legacy-console/Selectors.cs`. O diff de `fixtures-de-teste.md` acompanha a mudança.
  - `build.mh` monta um repositório bare por combinação de "Combinação das fixtures por cenário" e pelos cenários de sincronização, sem compilar nada.
  - `fixture-patch.mh` e `fixture-document.mh` vão para `test-monorepo/`, e `src/tests/fake-ai/` sai.
  - `build.test.mh` cobre cada combinação, e `src/tests/e2e/sync.test.mh` continua passando.
- [ ] **F13-T04** (C#) FakeGitHub e testes C#. Depende da F13-T03. (F13-E04)
  - Os tokens ficam só com `token-raven`, com `contents:write` e `pulls`.
  - A API de issues e de labels sai, com os testes dela.
  - Os `AutomationContractTests` conferem o monorepo de teste novo contra o `AUTOMATION-CONTRACT.md`.
  - `Sources` perde o `FixtureDocument`, e o `.csproj` deixa de copiar `fixtures-de-teste.md`, se nada mais os ler.
- [ ] **F13-T05** (MHL) Regras de classificação. Depende da F13-T02. (F13-E05, F13-E09)
  - `raven/lib/classification.mh` é puro. Recebe os caminhos e os textos dos `.csproj` de uma automação e o `id` da pasta. Devolve o manifesto, o perfil e o `id` do perfil, ou o código do motivo, conforme "Regras de classificação" da `solucao.md`.
  - Os testes cobrem:
    - cada linha das duas tabelas de "Automações da classificação";
    - cada código que elas não exercitam;
    - comentários XML (`<!-- -->`) ignorados;
    - maiúsculas e minúsculas em `OutputType` e `PlatformTarget`;
    - o grupo de `Release` por cima do grupo sem condição;
    - o namespace do MSBuild nos projetos legados.
- [ ] **F13-T06** (MHL) Proposta. Depende da F13-T05. (F13-E06, F13-E09)
  - **Leitura.** `raven/lib/proposal.mh` lê a versão disponível pelos objetos do git (`ls-tree` e `show`), sem a árvore de trabalho: as pastas `automation/*`, as pendentes, o índice e os `.csproj`.
  - **Índice.** Junta as entradas ao índice e cobre quatro casos: sem índice, índice válido, `INVALID_INDEX` e `INDEX_CONFLICT`.
  - **Arquivos.** Reaproveita os perfis listados e gera os arquivos com o formatador do contrato.
  - **Impressão digital.** Calcula a impressão digital, conforme "Classificação" do `plano.md`.
  - **Testes.** Usam repositórios locais:
    - cada combinação de CL-01 a CL-07 e de CL-12 produz os arquivos e os desfechos esperados;
    - a mesma entrada dá a mesma impressão digital;
    - um índice existente mantém as entradas e não altera os perfis listados.
- [ ] **F13-T07** (MHL) Commit e push. Depende da F13-T06. (F13-E07, F13-E09)
  - **Commit.** Montado sobre o commit disponível num índice temporário, sem mudar a árvore de trabalho nem o índice da cópia. A identidade e a mensagem vêm do glossário.
  - **Push.** Vai com `--force-with-lease` para `refs/heads/dracarys/classification`, e o `RAVEN_GITHUB_TOKEN` fica só no ambiente do `git`.
  - **Testes.** Usam repositórios bare locais:
    - o commit tem como pai o disponível e só acrescenta os arquivos gerados;
    - `git status --porcelain` da cópia continua vazio;
    - um lease vencido falha sem sobrescrever a branch.
- [ ] **F13-T08** (MHL) Pull request. Depende da F13-T07. (F13-E07, F13-E09)
  - **Decisão.** A decisão pura do desfecho segue a tabela de "Classificação" do `plano.md`. Ela parte dos pull requests da branch, da impressão digital e do pai do commit da branch.
  - **Chamadas.**
    - listar os pull requests por `head` e estado;
    - `POST pulls`, em que um 422 "already exists" leva a nova leitura;
    - `PATCH` do título e da descrição.
  - **Título e descrição.**
    - o título do glossário;
    - as automações classificadas, com `id`, `kind`, perfil e projeto;
    - os perfis novos;
    - as automações deixadas de fora, com o código;
    - o marcador da impressão digital.
  - **Testes.** Cada linha da tabela de desfechos, com as respostas do GitHub como dados (`GitHubCall` e `GitHubResponse`).
- [ ] **F13-T09** (MHL) Registro e loop. Depende da F13-T08. (F13-E08, F13-E09)
  - **Tabela.** Uma tabela de ciclos de classificação no `schema.sql` do Raven, conforme "Registro" do `plano.md`. O `Schemas` e os testes de esquema acompanham.
  - **Loop.** O `RavenSync` roda a classificação, dentro de `try`, depois de uma sincronização bem-sucedida. Ela grava o desfecho e escreve no log:
    - uma linha por ciclo;
    - uma linha por automação deixada de fora.
  - **Documentos.** O `raven/README.md`, o `src/agents/README.md` e o `VARIABLES.md` acompanham, inclusive o uso do `RAVEN_GITHUB_TOKEN`.
  - **Testes de processo do loop.**
    - uma falha da classificação não derruba o loop nem altera o registro da sincronização;
    - o token não aparece no stdout, no stderr nem no `--state-dir`.
- [ ] **F13-T10** (MHL) E2E. Depende das F13-T09 e F13-T04. (F13-E10)
  - **Suíte.** `src/tests/e2e/classification.test.mh` roda com o `fake-github` do compose e com o Raven no host, por `mhl run` com `DRACARYS_MAX_CYCLES`. Cobre CL-01 a CL-13, com as combinações de `fixtures-de-teste.md`.
  - **Controle do FakeGitHub.** O merge e o fechamento do pull request passam pelo `/_control`. A falha de CL-13 vem da injeção de falhas.
  - **Regressão.** `src/tests/e2e/sync.test.mh` continua passando.

## Resultado esperado
A cada ciclo, o Raven mantém a cópia sincronizada. Quando há automações pendentes que as regras resolvem, existe um único pull request aberto da branch `dracarys/classification`, com os manifestos, os perfis novos e o índice. O que as regras não resolvem fica de fora, com o motivo no registro, no log e na descrição do pull request.

## Critérios de aceite
- **F13-CA01 a F13-CA13 (CL-01 a CL-13).**
  - Dadas as combinações de "Combinação das fixtures por cenário",
  - quando o Raven roda os ciclos do cenário no E2E,
  - então cada Então do cenário de `cenarios-de-teste.md` vale no GitHub do FakeGitHub e no SQLite do Raven, e cada cenário tem o seu teste em `classification.test.mh`.
- **F13-CA14 (MO-01, MO-02, MO-04, MO-05 e MO-06).**
  - Dado o monorepo de teste novo,
  - quando roda `sync.test.mh`,
  - então todos os cenários de sincronização passam.
- **F13-CA15 (limpeza).**
  - Dado o código da fase,
  - quando roda `git grep -niE 'drogon|gendry|samwell' -- src`,
  - então nada é encontrado, e `mhl lint`, `mhl test` e `dotnet test` passam.
- **F13-CA16 (credencial e cópia).**
  - Dado um ciclo que publica a branch e abre o pull request,
  - quando ele termina,
  - então o valor do token não aparece no stdout, no stderr nem no `--state-dir`, e `git status --porcelain` da cópia local está vazio.

## Verificação
```sh
export MHL_BUNDLED_EXTENSIONS="$HOME/.cache/dracarys/extensoes"
mhl lint src/agents && mhl lint src/tests
mhl test src/agents
mhl test src/tests/test-monorepo
dotnet build src/Dracarys.slnx && dotnet test src/Dracarys.slnx
docker compose -f src/tests/e2e/compose.test.yml up -d --build fake-github
mhl test src/tests/e2e/sync.test.mh
mhl test src/tests/e2e/classification.test.mh
docker compose -f src/tests/e2e/compose.test.yml down -v
git grep -niE 'drogon|gendry|samwell' -- src
```

## Fora do escopo e pendências
- O site `doc/site/` ainda descreve o escopo anterior e fica como está até o usuário pedir a atualização.
- Reclassificar uma automação que já tem manifesto, classificar por IA e executar, corrigir ou migrar automações.
