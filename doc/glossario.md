# Glossário

O código e os contratos estão em inglês, e a prosa de `doc/` e `specs/`, em português (decisão do usuário de 2026-12-06). Este glossário é a fonte única da correspondência entre os nomes. Um nome novo de contrato entra aqui antes de ser usado: variável, tabela, coluna, código, ref, branch, arquivo ou campo do contrato. O glossário do escopo anterior, com os nomes do Drogon, do Gendry e do Samwell, está no backup, em `~/dev/dracarys-backup/doc/glossario.md`.

O nome do agente, **Three-Eyed Raven**, não muda.

## Entradas e módulos

| Nome | Onde | Significado |
|---|---|---|
| `loop workflow RavenSync` | `raven/sync.mh` | O loop do Raven: sincroniza e, depois, classifica. |
| `workflow ValidateRaven` | `raven/validate.mh` | A validação da configuração na partida. |
| `RavenConfig` | `raven/lib/raven-config.mh` | A declaração das variáveis do Raven, que a partida e o loop conferem. |
| `Sync` | `raven/lib/sync.mh` | Uma sincronização da cópia, com as tentativas. |
| `SyncOperations` | `raven/lib/sync-operations.mh` | As operações `git` de uma tentativa: clone, fetch, pull e a publicação da versão disponível. |
| `SyncRuns` | `raven/lib/sync-runs.mh` | O registro dos ciclos em `sync_run`. |
| `SyncLoop`, `RavenSchemaSql` | `raven/lib/sync-loop.mh` | O apoio ao loop: partida, um ciclo por iteração e a espera. |
| tipos `SyncConfig`, `SyncAttempt`, `SyncOutcome` | `raven/lib/types.mh` | Os tipos da sincronização. |
| `Config`, `Variable`, `VariableKind` | `common/config.mh` | A declaração tipada das variáveis e a validação. |
| `CommonVariables` | `common/variables.mh` | As variáveis comuns, os formatos de domínio e a lista de credenciais que os filhos não herdam. |
| `Shell`, `ShellOptions`, `ShellResult` | `common/shell.mh` | Os comandos externos. |
| `Git`, `Repository`, `PushOptions`, `PushResult` | `common/git.mh` | Os comandos `git`, com o credential helper e a guarda do diretório. |
| `Db`, `Agent`, `Sqlite` | `common/db.mh` | O SQLite do agente. |
| `Clock` | `common/clock.mh` | O relógio em UTC. |
| `Monorepo` | `common/monorepo.mh` | A cópia do monorepo e a sua versão disponível. |
| `AutomationContract` | `common/automation-contract.mh` | As regras do contrato mínimo e o formatador do índice, do manifesto e do perfil. |
| `GitHub`, `GitHubRepository`, `GitHubPull`, `GitHubCall`, `GitHubResponse` | `common/github.mh` | A API REST do GitHub: pull requests e refs de branch. |
| `TestSupport`, `TestConfigs`, `Schemas`, `SyncSupport` | `tests/` | O apoio dos testes MHL. |

## Variáveis de ambiente

Os formatos e os padrões estão em [`src/agents/VARIABLES.md`](../src/agents/VARIABLES.md).

| Nome | Significado |
|---|---|
| `DRACARYS_DATA_DIR` | diretório de dados da instância |
| `DRACARYS_MONOREPO_URL` | URL do monorepo para o git |
| `DRACARYS_MONOREPO` | repositório do monorepo no GitHub, `owner/repo` |
| `GITHUB_API_URL` | URL da API REST do GitHub |
| `RAVEN_DB` | banco SQLite do Raven |
| `RAVEN_BRANCH` | branch monitorada |
| `RAVEN_INTERVAL` | intervalo entre ciclos |
| `RAVEN_MAX_ATTEMPTS` | máximo de tentativas por ciclo de sincronização |
| `RAVEN_ATTEMPT_TIMEOUT` | tempo limite de cada tentativa |
| `RAVEN_RETRY_FAILURES` | classificações de falha do git que são repetidas |
| `RAVEN_GITHUB_TOKEN` | credencial do Raven no GitHub |
| `MHL_BUNDLED_EXTENSIONS` | pasta do bundle de extensões do MHL |
| `DRACARYS_MAX_CYCLES` | número de voltas do loop nos testes |
| `DRACARYS_CLOCK_OFFSET`, `DRACARYS_TEST_TIMEOUT`, `DRACARYS_TEST_SCENARIO`, `DRACARYS_TEST_AGENT` | variáveis só de teste |

## Monorepo e contrato

| Nome | Significado |
|---|---|
| `dracarys.json`, na raiz | índice |
| `automations` | as automações do índice: `id` → caminho do manifesto |
| `profiles` | os perfis do índice: `id` → caminho do arquivo |
| `automation/<id>/` | pasta da automação |
| `automation/<id>/dracarys.json` | manifesto da automação |
| `profiles/<perfil>.json` | arquivo de perfil |
| `id`, `kind`, `profile`, `project` | campos do manifesto: identificador, tipo, perfil e projeto |
| `console`, `winforms` | valores de `kind`: Console e Windows Forms |
| `os`, `architecture`, `runtime`, `build_tool`, `requires_desktop` | campos do perfil: sistema, arquitetura, runtime, ferramenta de build e sessão de desktop |
| `windows`, `linux` | valores de `os` |
| `x86`, `x64`, `arm64` | valores de `architecture` |
| `.NETFramework X.Y[.Z]`, `Microsoft.NETCore.App X.Y`, `Microsoft.WindowsDesktop.App X.Y` | valores de `runtime` |
| `msbuild`, `dotnet` | valores de `build_tool` |
| `AUTOMATION-CONTRACT.md` | o contrato em inglês, em `src/tests/test-monorepo/` |

## Sincronização

| Nome | Significado |
|---|---|
| `<DRACARYS_DATA_DIR>/monorepo` | cópia local do monorepo |
| `refs/dracarys/available` | versão disponível |
| `sync_run` | ciclo de sincronização: `id`, `started_at`, `ended_at`, `status`, `branch`, `commit_sha`, `failed_operation`, `error`, `attempts` |
| `in_progress`, `succeeded`, `failed` | situações de `sync_run.status` |
| `clone`, `fetch`, `pull`, `unknown` | valores de `sync_run.failed_operation` |
| `GIT_TRANSIENT`, `GIT_PERMANENT` | classificação de uma falha do git: passageira ou permanente |
| `monorepo unavailable for execution` | erro do primeiro ciclo que falha sem cópia |

## Classificação

| Nome | Significado |
|---|---|
| automação pendente | pasta `automation/<id>/` sem `dracarys.json` (prosa) |
| `dracarys/classification` | branch da classificação |
| `<os>-<framework>-<architecture>-<build_tool>[-desktop]` | formato do `id` de um perfil gerado, como `windows-net48-x86-msbuild-desktop` |
| impressão digital, `fingerprint` | id de blob do git da listagem canônica do conteúdo gerado |
| `<!-- dracarys-classification: <fingerprint> -->` | marcador da impressão digital na descrição do pull request |
| `Three-Eyed Raven <raven@dracarys.localhost>` | autor do commit da classificação |
| `raven: classify <n> automations` | mensagem do commit, no singular quando `n` é 1 |
| `Classify <n> automations` | título do pull request, no singular quando `n` é 1 |
| `nothing_pending` | desfecho: nenhuma automação pendente |
| `nothing_classified` | desfecho: há pendentes, e nenhuma foi classificada |
| `up_to_date` | desfecho: o pull request aberto já tem o conteúdo e a base atuais |
| `updated` | desfecho: o pull request aberto foi atualizado |
| `opened` | desfecho: um pull request foi aberto |
| `declined` | desfecho: o mesmo conteúdo já foi recusado num pull request fechado sem merge |
| `failed` | desfecho: o push ou o GitHub falhou |
| `INVALID_AUTOMATION_ID` | o nome da pasta não é um `id` válido |
| `NO_EXECUTABLE_PROJECT` | nenhum `.csproj` com `OutputType` `Exe` ou `WinExe` |
| `SEVERAL_EXECUTABLE_PROJECTS` | mais de um `.csproj` executável |
| `UNREADABLE_PROJECT` | uma propriedade usada pelas regras depende de `$(...)` |
| `NO_TARGET_FRAMEWORK` | o projeto não declara o framework |
| `SEVERAL_TARGET_FRAMEWORKS` | o projeto declara `TargetFrameworks` |
| `UNSUPPORTED_TARGET_FRAMEWORK` | o framework está fora das regras |
| `UNSUPPORTED_UI` | o projeto usa WPF |
| `UNSUPPORTED_ARCHITECTURE` | o `PlatformTarget` está fora das regras |
| `INDEX_CONFLICT` | o índice lista o `id` com outro caminho |
| `INVALID_INDEX` | o índice da raiz não segue o contrato |
