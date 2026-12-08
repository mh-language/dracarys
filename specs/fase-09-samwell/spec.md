# Fase 09: Migração de automações legadas para o Linux (Samwell Tarly)

## Objetivo
Implementar o "Passo a passo do Samwell Tarly" e o "Histórico de migração" da `solucao.md`, com a migração por pull request decidida pelo usuário em 2026-12-06. Uma vez por dia e por monorepo, o Samwell:
- reserva o ciclo da data local;
- seleciona uma automação legada elegível: .NET Framework de qualquer versão, ou .NET Core e .NET moderno anteriores ao destino;
- avalia as dependências;
- porta a automação, com IA, para o .NET LTS de destino no Linux, convertendo Windows Forms em Console;
- verifica a candidata no perfil Linux de destino com compilação, testes e o analisador CA1416, sem executar a origem;
- publica a branch de migração e pede ao Raven o pull request.

A validação do comportamento é humana, no pull request. Depois do merge, a versão migrada é a versão da branch base, e o Drogon a executa pela sincronização normal. Não há tag, release, catálogo de versões migradas nem `DROGON_MIGRATED_VERSIONS`.

## Dependências
- Fase 08: módulo de IA, reservas por refs e a abertura de PR no Raven (`OpenPullRequest`).
- Fase 07: entregas e A2A.
- Fase 05: execução e catálogo, para a execução da versão migrada depois do merge.
- Fase 04: sincronização do Raven.
- Fase 03: monorepo de teste e FakeGitHub.

## Cenários cobertos
MI-01 a MI-09, todos no Linux. Nenhum cenário de migração depende de host Windows.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F09-E01 | Alinhamento do código existente à migração por PR: variáveis, esquemas, entregas e FakeGitHub | `src/agents/samwell/validate.mh`, `src/agents/*/schema.sql`, `src/agents/common/deliveries.mh`, `src/agents/VARIABLES.md`, `src/tests/FakeGitHub/` |
| F09-E02 | Ciclo diário: horário e fuso, reserva `refs/dracarys/migration/<date>` e retomada | `src/agents/samwell/samwell.mh`, `src/agents/samwell/lib/cycle.mh` |
| F09-E03 | Seleção das automações legadas | `src/agents/samwell/lib/selection.mh` |
| F09-E04 | Avaliação de projetos e dependências | `src/agents/samwell/lib/assessment.mh` |
| F09-E05 | Porte por IA em área isolada, com Windows Forms convertido em Console | `src/agents/samwell/lib/migration.mh` |
| F09-E06 | Verificação no perfil Linux de destino: compilação, testes e CA1416 | `src/agents/samwell/lib/verification.mh` |
| F09-E07 | Publicação da branch de migração e pedido do PR | `src/agents/samwell/lib/publication.mh` |
| F09-E08 | Histórico de migração no SQLite do Samwell | `src/agents/samwell/schema.sql`, `src/agents/samwell/lib/history.mh` |
| F09-E09 | Skill `OpenPullRequest` do Raven para o Samwell e o serviço `raven-a2a-samwell` | `src/agents/raven/a2a-samwell/OpenPullRequest.mh`, `src/tests/e2e/compose.test.yml` |
| F09-E10 | Variantes do monorepo de teste, testes MHL e cenários E2E | `src/tests/`, `src/agents/samwell/tests/*.test.mh`, `src/tests/e2e/migration.test.mh` |

## Tarefas
- [x] **F09-T01** Alinhar o código existente à migração por PR. Os nomes novos de colunas e valores entram antes no `doc/glossario.md`, na seção "Nomes acrescentados com a migração por pull request".
  - Variáveis do Samwell:
    - sai `SAMWELL_VALIDATION_PROFILES`;
    - entram `SAMWELL_TARGET_PROFILE` (id de perfil, obrigatória) e `SAMWELL_BASE_BRANCH` (texto, obrigatória);
    - o `SAMWELL_GITHUB_TOKEN` passa a publicar branches de migração e ler PRs;
    - com `SAMWELL_ENABLED=true` fora do Linux, a validação da configuração recusa a partida, porque as verificações rodam no perfil Linux.
    
    Atualizar `validate.mh`, os testes, `src/agents/tests/configs.mh` e `VARIABLES.md`.
  - Esquemas:
    - `RegisterRelease` sai dos `CHECK` de `delivery` (Drogon, Gendry e Samwell) e de `Deliveries.operations()`;
    - o Raven perde a tabela `release`, aceita `OpenPullRequest` do remetente `samwell` e registra em `pull_request` os PRs de migração, que têm `automation_id` e não têm issue;
    - no Samwell, `migration_validation` passa a registrar as verificações (compilação, testes e CA1416) e `publication` passa a registrar a branch, o commit verificado, a entrega e o PR, sem tag nem release.
  - FakeGitHub:
    - saem as releases e o escopo `releases`;
    - a listagem de PRs filtra por `state` (`open`, `closed`, `all`) e `head`, e informa `merged`;
    - a API de controle faz o merge e o fechamento sem merge de um PR, para os testes. (F09-E01)
- [x] **F09-T02** Escrever o ciclo diário. No horário `SAMWELL_DAILY_TIME` do fuso `SAMWELL_TIME_ZONE`, quando `SAMWELL_ENABLED=true`:
  - antes de reservar, conferir que `SAMWELL_TARGET_PROFILE` está no índice `dracarys.json` da ponta de `SAMWELL_BASE_BRANCH`, com `os: linux` e o runtime do .NET de `SAMWELL_TARGET_DOTNET`. Sem isso, o ciclo não reserva o dia e registra o problema no log, citando a variável;
  - criar `refs/dracarys/migration/<YYYY-MM-DD>` por compare-and-swap, com `{instance, automation_id, source_commit, target_framework, reserved_at}`, gravando a automação e o commit **antes** da avaliação;
  - se a ref já existir para a data, retomar a mesma automação e o mesmo commit (reinício ou retentativa);
  - se não houver candidata elegível, encerrar o ciclo registrando "sem candidata". (F09-E02)
- [x] **F09-T03** Escrever a seleção:
  - parte das automações de `SAMWELL_ELIGIBLE_AUTOMATIONS` listadas no índice da branch base; a pasta e o projeto vêm do índice e do manifesto que ele aponta;
  - é legada a automação cujo projeto:
    - usa .NET Framework de qualquer versão: `TargetFrameworkVersion` no formato antigo, ou TFM de `net20` a `net48x`;
    - ou usa `netcoreappX.Y`, ou `netX.Y` anterior a `SAMWELL_TARGET_DOTNET`.
    
    Com `TargetFrameworks`, vale o mais antigo;
  - o commit de origem é o último commit da branch base que alterou a pasta da automação;
  - exclui:
    - as automações com PR de migração aberto, para qualquer commit;
    - as que têm um PR fechado sem merge na branch `migration/<automation>/<commit>` do commit de origem atual;
    - as que têm `refs/dracarys/migration-blocks/<automation>/<commit>`;
  - ordena pelo .NET Framework primeiro e, dentro de cada grupo, pelo id. (F09-E03)
- [x] **F09-T04** Escrever a avaliação, cobrindo:
  - todos os projetos da solução;
  - `ProjectReference`, `PackageReference` e `packages.config`;
  - `Reference` com `HintPath`, DLLs nativas e COM (`COMReference`);
  - APIs específicas do Windows: `System.Windows.Forms`, `System.Drawing`, `System.Web`, WCF, Remoting, AppDomain, registro e P/Invoke em DLLs do Windows;
  - o que impede a execução no Linux, como os caminhos com `\`;
  - arquitetura e desktop.

  Para cada dependência, grava em `assessed_dependency` a compatibilidade com o .NET moderno no Linux, a substituição viável ou o bloqueio. A IA ajuda a classificar casos não catalogados, mas o registro é sempre estruturado. Um bloqueio encerra o ciclo `blocked` com `DEPENDENCY_BLOCKED` e o projeto que usa a dependência (MI-04). (F09-E04)
- [ ] **F09-T05** Escrever o porte em `DRACARYS_DATA_DIR/samwell/migration/<date>/` (a pasta do ciclo, decisão aprovada na F09-T04):
  - a IA converte o csproj para SDK-style com o `TargetFramework` de `SAMWELL_TARGET_DOTNET`, sem `-windows`, `UseWindowsForms` ou `UseWPF`;
  - para Windows Forms, separa a lógica da interface e troca as interações por argumentos, configuração, saída e códigos de retorno, no contrato da automação (`--dracarys-parameters` e `--dracarys-result`);
  - o manifesto da automação passa a ter `kind: console` e `profile` igual a `SAMWELL_TARGET_PROFILE`;
  - se a conversão for inviável, o ciclo termina `blocked` com `CONSOLE_CONVERSION_BLOCKED` e o controle, a interação ou a dependência que a impediu (MI-03).

  O módulo de IA da Fase 08 é usado com as variáveis `SAMWELL_AI_*` e credencial própria. (F09-E05)
- [ ] **F09-T06** Escrever a verificação no perfil de destino, sem executar a origem:
  - compilação com o SDK da imagem e o CA1416 como erro (`-p:WarningsAsErrors=CA1416`);
  - os testes dos projetos de teste da solução, quando existem (`skipped` quando não há);
  - cada verificação vai para o histórico com o resultado e a saída relevante.

  Desfechos `blocked`: `BUILD_FAILED`, `TESTS_FAILED` ou `WINDOWS_ONLY_API`, este com a API, o local de uso e a saída do analisador (MI-06). (F09-E06)
- [ ] **F09-T07** Escrever a publicação:
  - commit da candidata verificada na branch `migration/<automation>/<commit>`, com `<commit>` igual aos 12 primeiros caracteres do commit de origem, a partir da ponta de `SAMWELL_BASE_BRANCH`;
  - push com `SAMWELL_GITHUB_TOKEN` pelo credential helper, sem o token no argv.

  Se a branch já existir (publicação retomada), o Samwell confere que ela aponta para o commit verificado do histórico e a reutiliza. Se ela apontar para outro commit, refaz a verificação nesse commit (MI-05). (F09-E07)
- [ ] **F09-T08** Pedir o PR ao Raven:
  - entrega `OpenPullRequest` com `{notification_id, automation_id, source_branch, target_branch, validated_commit, description, checks}`, reenviada até `opened`;
  - a descrição traz a avaliação, as mudanças feitas, a conversão de Windows Forms quando houve e o roteiro de validação humana (executar a versão migrada no Linux com dados reais e comparar com o resultado da legada);
  - com `revalidate`, o Samwell refaz a verificação na ponta da branch e envia uma nova entrega;
  - o número e a URL do PR vão para o histórico, e o ciclo termina `proposed`. (F09-E07)
- [ ] **F09-T09** Escrever `OpenPullRequest` no servidor `raven-a2a-samwell`, reutilizando a abertura de PR da Fase 08:
  - confere que a branch é `migration/<automation_id>/…`, que a automação está no índice da branch base e que a branch aponta para `validated_commit`; se ela mudou, devolve `revalidate`;
  - o PR é único pela branch: o 422 do GitHub leva à busca do PR existente;
  - registra o PR com `automation_id` e devolve `opened` com o número e a URL;
  - acrescentar o serviço `raven-a2a-samwell` ao compose E2E. (F09-E09)
- [ ] **F09-T10** Escrever o histórico: um registro por automação selecionada, com o monorepo, a data local, a automação, o commit de origem e o destino. Ele acumula:
  - as dependências avaliadas, as retentativas e as verificações;
  - a conversão de Windows Forms em Console;
  - o desfecho e, em caso de bloqueio, a justificativa e as evidências;
  - em caso de PR, a branch, o commit verificado e o número e a URL do PR.

  Um bloqueio também cria `refs/dracarys/migration-blocks/<automation>/<commit>` com a justificativa. Uma tentativa em outro dia cria um novo registro. (F09-E08)
- [ ] **F09-T11** Acrescentar ao construtor do monorepo de teste as variantes de `fixtures-de-teste.md`: `winforms-convertible`, `winforms-interactive`, `incompatible-dependency`, `windows-only-api`, `interrupted-publication`, `two-eligible`, `migration-history`, `legacy-versions` e `human-decision`. Acrescentar também as respostas simuladas da IA, com o patch de migração de cada uma, e um perfil Linux de destino no índice. (F09-E10)
- [ ] **F09-T12** No E2E:
  - duas instâncias do Samwell com o mesmo horário e fuso;
  - o relógio controlado;
  - os cenários MI-01 a MI-09;
  - no MI-02, o merge do PR pela API de controle do FakeGitHub, a sincronização do Raven e a execução da versão migrada pela API, com a soma e os pedidos da versão legada. (F09-E10)

## Resultado esperado
Em cada data local, um único ciclo por monorepo seleciona no máximo uma automação legada, com prioridade para o .NET Framework. Uma candidata que compila, passa nos testes e não usa API exclusiva do Windows vira um PR único, com a avaliação e o roteiro de validação. Uma pessoa decide o merge. Depois do merge, o Drogon executa a versão migrada no perfil Linux. Bloqueios e PRs fechados sem merge ficam justificados, não se repetem no mesmo commit de origem e não impedem as outras automações nos dias seguintes. O histórico preserva todos os ciclos.

## Critérios de aceite
- **F09-CA01 (MI-01)**
  - Dadas duas instâncias no mesmo horário e fuso, com duas automações elegíveis,
  - quando chega o horário,
  - então:
    - só uma instância obtém `refs/dracarys/migration/<date>`;
    - só uma automação é selecionada e avaliada;
    - um reinício durante o processamento retoma a mesma automação e o mesmo commit;
    - a outra automação continua elegível no dia seguinte.
- **F09-CA02 (MI-02)**
  - Dada a fixture `winforms-convertible`,
  - quando o Samwell roda o ciclo,
  - então:
    - a branch `migration/<automation>/<commit>` tem a candidata Console, com o manifesto em `kind: console` e `SAMWELL_TARGET_PROFILE`;
    - existe um único PR com a avaliação, as verificações e o roteiro de validação;
    - o histórico tem o número e a URL do PR;
    - depois do merge e da sincronização, o Drogon executa a versão migrada no perfil Linux com o resultado da legada.
- **F09-CA03 (MI-03)**
  - Dada a fixture `winforms-interactive`,
  - quando o Samwell tenta a conversão,
  - então o ciclo termina `blocked` com `CONSOLE_CONVERSION_BLOCKED` e a interação que impediu a conversão, e não há branch de migração nem PR.
- **F09-CA04 (MI-04)**
  - Dada uma dependência transitiva que exige .NET Framework e não tem substituição, com outra automação elegível,
  - quando o Samwell avalia,
  - então:
    - o histórico registra a dependência, o projeto que a usa e a incompatibilidade;
    - existe `refs/dracarys/migration-blocks/<automation>/<commit>`;
    - nenhum PR é criado;
    - a outra automação fica para um ciclo posterior.
- **F09-CA05 (MI-05)**
  - Dada a branch de migração publicada e o ciclo interrompido antes do pedido do PR,
  - quando o mesmo ciclo é retomado,
  - então a branch existente é reutilizada depois da conferência do commit, e existe um único PR.
- **F09-CA06 (MI-06)**
  - Dada a fixture `windows-only-api`,
  - quando o Samwell verifica a candidata,
  - então o ciclo termina `blocked` com `WINDOWS_ONLY_API`, o histórico traz a API, o local e a saída do analisador, e nenhum PR é criado.
- **F09-CA07 (MI-07)**
  - Dada uma primeira tentativa bloqueada e um commit posterior que substitui a dependência,
  - quando o Samwell migra em outro dia, abre o PR e reinicia,
  - então existem dois registros distintos, com datas e commits diferentes: o anterior preserva o motivo do bloqueio, e o novo traz as verificações, a branch, o commit verificado e o número e a URL do PR.
- **F09-CA08 (MI-08)**
  - Dada a fixture `legacy-versions`,
  - quando o Samwell seleciona em dias seguidos,
  - então seleciona primeiro a automação .NET Framework 3.5, depois as automações `netcoreapp2.1` e `net6.0` em ordem de id, e nunca a automação no .NET de destino.
- **F09-CA09 (MI-09)**
  - Dada a fixture `human-decision`,
  - quando o Samwell seleciona,
  - então nenhuma das duas automações é selecionada; depois de um novo commit na pasta da automação com o PR fechado, ela volta a ser elegível.
- **F09-CA10**
  - Dado `SAMWELL_TARGET_PROFILE` fora do índice ou com `os` diferente de `linux`,
  - quando chega o horário,
  - então o ciclo não reserva o dia, e o log cita a variável e o problema.

## Verificação
```sh
mhl lint src/agents && mhl test src/agents
dotnet test src/tests
docker compose -f src/tests/e2e/compose.test.yml down -v
docker compose -f src/tests/e2e/compose.test.yml up -d --build
mhl test src/tests/e2e/migration.test.mh
docker compose -f src/tests/e2e/compose.test.yml down -v
```

## Fora do escopo e pendências
- A homologação com uma automação .NET Framework real e um fornecedor de IA real, ainda "em definição" em `cenarios-de-teste.md`.
- Na instalação Windows, o Samwell fica desabilitado: as verificações exigem o perfil Linux de destino.
