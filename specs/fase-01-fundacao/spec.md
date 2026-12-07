# Fase 01: Fundação

## Objetivo
Criar o projeto MHL dos agentes e as ferramentas comuns que todas as fases usam: configuração, shell, git, banco e relógio. Também os esquemas SQLite dos quatro agentes e a validação de configuração na partida de cada um. Ao fim da fase, qualquer agente se recusa a iniciar com configuração inválida e informa a variável e o problema.

> **Revisão de 2026-12-06 (MHL 3.1.0).** A fase foi concluída com o MHL 3.0.0 e o `mhl.data.sqlite` 1.0.0. Com a adoção do 3.1.0 e do 1.0.1, o código mudou em quatro pontos: `common/db.mh` deixou de recusar um segundo banco no processo e tem um banco de teste por agente; `common/clock.mh` converte fusos com `time.format(…, zone:)`, sem `date` nem `pwsh`; `common/shell.mh` remove as credenciais do ambiente dos processos filhos; e `common/config.mh` lê as variáveis com `sensitive:`. As tarefas abaixo descrevem a entrega original. O registro da revisão está no [`progresso.md`](../progresso.md).

## Dependências
Fase 00 concluída, com as premissas confirmadas ou os ajustes aprovados.

## Cenários cobertos
- **IN-04** Identificar erros de configuração na inicialização, nas variantes "variável obrigatória ausente" e "timeout `abc`".

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F01-E01 | Projeto MHL e pin da extensão `mhl.data.sqlite` 1.0.0 por sha256, distribuída por bundle (decisão da Fase 00) | `src/agents/mhlproj.json`, `src/deployment/extensions.pin.json` |
| F01-E02 | Configuração. Declaração tipada das variáveis, regra pura `problems(declaration, raw)` e `require_valid` para o hook | `src/agents/common/config.mh` |
| F01-E03 | Shell. Wrapper de `cmd.exec` que confere `exit_code`, com timeout vindo de env | `src/agents/common/shell.mh` |
| F01-E04 | Git. Clone, fetch, pull, `rev-parse` completo, `update-ref`, `archive` com `tar` e push com credential helper | `src/agents/common/git.mh` |
| F01-E05 | Banco. Abertura, aplicação do esquema, WAL, listas por `json_each` e utilidades de data | `src/agents/common/db.mh` |
| F01-E06 | Relógio. Agora em UTC, deslocamento de teste e conversão para a hora local de um fuso IANA | `src/agents/common/clock.mh` |
| F01-E07 | Esquemas SQLite dos quatro agentes | `src/agents/{drogon,raven,gendry,samwell}/schema.sql` |
| F01-E08 | Validação de partida de cada agente | `src/agents/{drogon,raven,gendry,samwell}/validate.mh` |
| F01-E09 | Referência das variáveis por agente: nome, obrigatoriedade, formato, unidade e padrão | `src/agents/VARIABLES.md` |
| F01-E10 | Seção "Decisões de implementação" na `solucao.md` | `doc/solucao.md` |

## Tarefas
- [x] **F01-T01** Criar `src/agents/` com `mhlproj.json` e `src/deployment/extensions.pin.json`, no formato `{"extensions": {"mhl.data.sqlite": "https://github.com/mh-language/mhl-core-runtime/releases/download/packages-v1.1.0/mhl-sql-sqlite.tar.gz#sha256=6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf"}}`. A extensão **não** é vendorizada no projeto: o lock do projeto sombrearia o bundle e só traria o binário do host (F00-T08). O desenvolvimento gera um bundle local com `mhl extension bundle src/deployment/extensions.pin.json --out <dir> --target <os>/<arch>` e o aponta em `MHL_BUNDLED_EXTENSIONS`. O `.gitignore` exclui `.mhl/` inteiro. Documentar esse passo em `src/agents/README.md`. (F01-E01)
- [x] **F01-T02** Escrever `config.mh`:
  - Tipos: `Text`, `Integer` (com mínimo), `Duration` (`<n>ms|s|m|h`), `Boolean` (`true` ou `false`), `Choice` (valores aceitos), `List` (separada por vírgula), `TimeOfDay` (`HH:MM`), `TimeZone` (IANA, validado por `Clock.is_valid_time_zone`, porque o `date` aceita fuso inexistente sem erro), `Url` e `Pattern` (expressão regular com o formato descrito em palavras na mensagem, acrescentado no F01-T08 para `owner/repo`, caminho absoluto, identificador da instância e `netX.Y`).
  - A regra é pura: `problems(declaration, raw)` devolve uma lista no formato `"<NAME>: <problem>"`.
  - Variável vazia conta como ausente.
  - Nenhuma mensagem cita o valor recebido.
  - `require_valid(declaration)` lê cada variável com `env()` e chama `fail("invalid configuration at startup: …")` uma única vez, com todos os problemas.
  - Nenhum valor é guardado em `var` do workflow. (F01-E02)
- [x] **F01-T03** Escrever `shell.mh` com `must_run(argv, options)`, que falha com o comando e o stderr resumido, e `try_run(argv, options)`, que devolve `{stdout, stderr, exit_code}`. O timeout vem de env. O estouro do timeout, o binário inexistente e o `cwd` inexistente lançam; `try_run` os converte em resultado com um código próprio. O stdout capturado não tem limite no MHL (F00-T05), então o que vai para o SQLite ou para logs é só um trecho final limitado (por exemplo, 64 KiB). Nenhum argumento sensível é registrado em log. (F01-E03)
- [x] **F01-T04** Escrever `git.mh`:
  - As operações recebem um `Repository {dir, credential?, timeout_variable?, timeout?}`, em que `credential` é o **nome** da variável do token, porque a credencial e o timeout mudam por agente.
  - `clone(repo, url, branch)`, `fetch(repo)`, `pull(repo)` (`pull --ff-only`), `sha(repo, ref)` (40 caracteres), `remote_sha(repo, branch)` e `update_ref(repo, ref, sha)`.
  - `materialize(repo, sha, target)`, com `git archive` e `tar -xf`.
  - `push(repo, refspec, options)`, com o token por credential helper lido do ambiente e nunca em argv. O helper lê a variável do token e entra por `git -c credential.helper= -c credential.helper=<helper>`, ou pelo equivalente em `GIT_CONFIG_COUNT`/`KEY`/`VALUE`. O argv leva só o nome da variável. O primeiro helper, **vazio**, zera a lista herdada da configuração de sistema e global: sem ele, um `osxkeychain` ou o `manager` do Git for Windows grava o token no cofre do sistema e passa a autenticar com ele mesmo depois de uma troca de token (F00-T11). A regra vale para todo comando `git` com remoto: `clone`, `fetch`, `pull`, `remote_sha` e `push`.
  - A classificação de falha `GIT_TRANSIENT` ou `GIT_PERMANENT` vem dos padrões de stderr e do código de saída. (F01-E04)
- [x] **F01-T05** Escrever `db.mh` com:
  - uma única `extension data Sqlite` com `path: Db.path()` e `read_only: false`, porque o `mhl.data.sqlite` 1.0.0 abre um único banco por processo (decisão aprovada; ver "Bloqueios e decisões");
  - `open(Agent.X)`, que escolhe `<AGENT>_DB` uma vez por processo e recusa troca, e `open_test()` para os testes;
  - `apply_schema(file)` com `execScript`;
  - `enable_wal()`;
  - `now()` em UTC no formato ISO 8601 com `Z`;
  - utilidades para lista JSON. (F01-E05)
- [x] **F01-T06** Escrever `clock.mh`:
  - `now_utc()` aplica `DRACARYS_CLOCK_OFFSET`, só quando definido.
  - `local_time(instant, time_zone)` devolve `{date: "YYYY-MM-DD", time: "HH:MM", second}`. Usa `date` com `TZ` no Linux e no macOS e `pwsh` no Windows, conforme `os.platform()`.
  - `is_valid_time_zone(time_zone)`: no Linux e no macOS, confere a existência de `/usr/share/zoneinfo/<time_zone>`; no Windows, a exceção do `pwsh` (F00-T14).
  - No Windows, o fuso passa por uma regex (`[A-Za-z0-9_+./ -]+`) antes de entrar no `-Command` do `pwsh`, e a mensagem de erro do `pwsh` é registrada sem os códigos de cor ANSI.
  - A época Unix vem de `time.diff(instant, "1970-01-01T00:00:00Z")`; o `date` usa `-d @<epoch>` no GNU e `-r <epoch>` no BSD. (F01-E06)
- [x] **F01-T07** Escrever os esquemas, todos idempotentes (`CREATE TABLE IF NOT EXISTS`), em ISO 8601 UTC e com JSON em colunas `JSON`. As colunas chamadas `commit` abaixo se chamam `commit_sha`, porque `COMMIT` é palavra reservada do SQLite e `commit` sem aspas é erro de sintaxe. (F01-E07)
  - **Drogon:**
    - `profile` (id, os, os_version, architecture, runtime, build_tool, requires_desktop, definition JSON, enabled);
    - `automation` (id, profile_id, kind, path, manifest JSON, enabled, source_version);
    - `catalog` (uma linha: commit_sha, loaded_at);
    - `command`:
      - identificação: id UUID, operation (`executions` ou `validations`), automation_id, origin, status;
      - entrada: parameters JSON, idempotency_key, content_hash, key_expires_at;
      - datas: created_at, started_at, finished_at;
      - execução: attempts, reserved_until, executed_version, candidate_version_id, profile_id, issue_number;
      - saída: result JSON, failure_class (a coluna `schedule_key` UNIQUE saiu em 2026-12-06, com o agendamento);
    - `attempt` (command_id, number, started_at, ended_at, outcome, failure_code, message, exit_code);
    - `delivery`, a fila de notificações da Fase 07.
  - **Raven:** `sync_run` (id, started_at, ended_at, status, branch, commit_sha, failed_operation, error, attempts), `notification` (notification_id PK, sender, operation, payload JSON, status, response JSON, received_at, updated_at), `issue_execution_link`, `pull_request` e `release`.
  - **Gendry:** `issue`, `fix_attempt`, `candidate`, `validation`, `handoff` e `delivery`.
  - **Samwell:** `cycle` (histórico: monorepo, local_date, automation_id, source_commit, target_framework, instance, status, outcome, justification), `assessed_dependency`, `cycle_attempt`, `migration_validation`, `publication` e `delivery`.
- [x] **F01-T08** Declarar as variáveis de cada agente em `validate.mh`, de acordo com "Configuração por agente" da `solucao.md`. Cada `validate.mh` é um workflow que só valida e encerra; o mesmo `require_valid` entra no `on session_start` dos loops das fases seguintes. (F01-E08)
  - **Comuns:** `DRACARYS_INSTANCE_ID`, `DRACARYS_DATA_DIR` (diretório persistente), `DRACARYS_MONOREPO_URL`, `DRACARYS_MONOREPO` (`owner/repo`) e `GITHUB_API_URL` (padrão `https://api.github.com`).
  - **Drogon:**
    - banco e catálogo: `DROGON_DB`, `DROGON_ENABLED_AUTOMATIONS`, `DROGON_ENABLED_PROFILES`;
    - agendamento: nenhuma variável desde 2026-12-06, quando o Dracarys deixou de agendar execuções (antes, `DROGON_SCHEDULER_ENABLED` e `DROGON_TIME_ZONE`);
    - execução: `DROGON_MAX_ATTEMPTS`, `DROGON_MAX_CONCURRENT`, `DROGON_ATTEMPT_TIMEOUT`, `DROGON_TIMEOUT_GRACE`, `DROGON_BUILD_TIMEOUT`;
    - triagem: `DROGON_RETRY_FAILURES`, `DROGON_ISSUE_FAILURES`;
    - credencial e monitor: `DROGON_GITHUB_TOKEN`, `DROGON_RAVEN_URL`, `DROGON_RAVEN_TOKEN`.
  - **Raven:**
    - sincronização: `RAVEN_DB`, `RAVEN_BRANCH`, `RAVEN_INTERVAL`, `RAVEN_TIME_ZONE`, `RAVEN_MAX_ATTEMPTS`, `RAVEN_ATTEMPT_TIMEOUT`, `RAVEN_RETRY_FAILURES`;
    - credencial: `RAVEN_GITHUB_TOKEN`.
  - **Gendry:**
    - correção: `GENDRY_DB`, `GENDRY_ENABLED_AUTOMATIONS`, `GENDRY_BASE_BRANCH`, `GENDRY_MAX_ATTEMPTS`, `GENDRY_MAX_CONCURRENT`, `GENDRY_ATTEMPT_TIMEOUT`;
    - IA: `GENDRY_AI_MODE` (`CLI` ou `API`), `GENDRY_AI_PROVIDER` (`claude`, `codex`, `copilot`, `anthropic` ou `openai`), `GENDRY_AI_MODEL`;
    - integrações: `GENDRY_GITHUB_TOKEN`, `GENDRY_API_URL`, `GENDRY_RAVEN_URL`, `GENDRY_RAVEN_TOKEN`.
  - **Samwell:**
    - ciclo diário: `SAMWELL_DB`, `SAMWELL_ENABLED`, `SAMWELL_DAILY_TIME`, `SAMWELL_TIME_ZONE`;
    - migração: `SAMWELL_ELIGIBLE_AUTOMATIONS`, `SAMWELL_TARGET_DOTNET`, `SAMWELL_VALIDATION_PROFILES`;
    - IA: `SAMWELL_AI_MODE`, `SAMWELL_AI_PROVIDER`, `SAMWELL_AI_MODEL`;
    - integrações: `SAMWELL_GITHUB_TOKEN`, `SAMWELL_RAVEN_URL`, `SAMWELL_RAVEN_TOKEN`.
  - Os nomes são definitivos ao fim desta fase e ficam em `VARIABLES.md`.
- [x] **F01-T09** Escrever `VARIABLES.md`, com uma tabela por agente: nome, obrigatória, tipo e formato, unidade, padrão e exemplo. Credenciais vêm marcadas como sensíveis. As credenciais com nome definido pelo Dracarys terminam em `_TOKEN`, porque o runtime mascara no log pelo nome da variável, e o sufixo garante isso. A regra do runtime (nome com `TOKEN`, `SECRET`, `PASSWORD`, `PASSWD`, `PASSPHRASE` ou `CREDENTIAL`, ou com `KEY` junto de `API`, `ACCESS`, `PRIVATE`, `SECRET`, `CLIENT`, `ENCRYPT` ou `SIGNING`; valor com 6 ou mais caracteres; `env(nome)` sem padrão) fica escrita no `VARIABLES.md`. As credenciais de nome fixado pelo fornecedor (`ANTHROPIC_API_KEY`, `CODEX_API_KEY`, `COPILOT_GITHUB_TOKEN`, `OPENAI_API_KEY`) são mascaradas e ficam numa seção à parte, como não declaradas no `validate.mh` (Fase 08). (F01-E09)
- [x] **F01-T10** Escrever os testes `mhl test` de configuração, shell, git (contra um repositório bare criado em `.mhl/test-tmp/` e limpo ao fim), banco (esquema aplicado duas vezes) e relógio, mais a regra pura de cada `validate.mh`.
- [x] **F01-T11** Escrever o teste de processo de IN-04, em `src/agents/tests/startup.test.mh` ou em um script equivalente registrado no relatório. Roda `mhl run <agent>/validate.mh` com o ambiente controlado e confere o código de saída, o stderr e a ausência de valores na mensagem.
- [x] **F01-T12** Acrescentar à `solucao.md` a seção "Decisões de implementação" com as decisões do plano:
  - reservas por refs;
  - A2A com um servidor por remetente;
  - credencial de IA do Samwell;
  - IA padrão Claude Code;
  - agendamento pelo sistema operacional: o `supercronic` do contêiner, com crontab por configuração, ou o Agendador de Tarefas acordam ciclos do Drogon, que deixa de ser daemon (substituída em 2026-12-06 pelo Drogon contínuo e, no mesmo dia, pela decisão "Sem agendamento");
  - contrato da automação por arquivos;
  - dublês de teste em C#;
  - um serviço por processo no compose;
  - MHL 3.0.0;
  - risco aceito: os processos filhos herdam o ambiente do agente, inclusive credenciais (F00-T05);
  - timeout da tentativa por `timeout -k` (F00-T06);
  - extensão SQLite por `pin.json` e bundle (F00-T08).

  Atualizar "Credenciais mínimas". (F01-E10)

## Resultado esperado
`src/agents` passa no lint e nos testes. Cada agente tem esquema e validação de partida. Com configuração inválida, `mhl run <agent>/validate.mh` termina com código 1 e uma mensagem em stderr que cita todas as variáveis com problema, sem os valores. Com configuração válida, termina com 0.

## Critérios de aceite
- **F01-CA01**
  - Dado `src/agents`,
  - quando se roda `mhl lint src/agents` e `mhl test src/agents`,
  - então o lint imprime `No problems found.` e os testes saem com código 0.
- **F01-CA02 (IN-04, variável ausente)**
  - Dado o ambiente do Drogon sem `DRACARYS_MONOREPO_URL`,
  - quando se roda `mhl run src/agents/drogon/validate.mh`,
  - então o código de saída é 1, o stderr contém `invalid configuration at startup` e `DRACARYS_MONOREPO_URL: missing`, e nenhum valor de variável aparece em stdout, stderr ou `.mhl/state`.
- **F01-CA03 (IN-04, timeout `abc`)**
  - Dado `DROGON_ATTEMPT_TIMEOUT=abc`,
  - quando se valida a partida,
  - então o stderr cita `DROGON_ATTEMPT_TIMEOUT` e o formato esperado, sem o valor `abc`.
- **F01-CA04**
  - Dada uma configuração válida de cada agente,
  - quando se roda cada `validate.mh`,
  - então todos terminam com código 0.
- **F01-CA05**
  - Dado um banco vazio,
  - quando o esquema de cada agente é aplicado duas vezes,
  - então não há erro, e as tabelas e os índices previstos existem (`sqlite_master`).
- **F01-CA06**
  - Dado um comando que sai com código 3,
  - quando executado por `Shell.must_run`,
  - então a chamada falha com o comando e o stderr.
  - Dado um timeout de `1s` vindo de env e um `sleep 5`,
  - então a chamada termina perto de 1 s.
- **F01-CA07**
  - Dado um repositório bare local com um commit,
  - quando `Git.clone`, `Git.sha` e `Git.materialize` rodam,
  - então o SHA tem 40 caracteres e os arquivos do commit aparecem no destino.
- **F01-CA08**
  - Dados o instante `2026-12-03T13:00:00Z` e o fuso `America/Sao_Paulo`,
  - quando se chama `Clock.local_time`,
  - então o resultado é a data `2026-12-03` e a hora `10:00`, no macOS e no contêiner Linux.
- **F01-CA09**
  - Dado `VARIABLES.md`,
  - quando comparado com as declarações dos quatro `validate.mh`,
  - então toda variável declarada está documentada, e vice-versa.
- **F01-CA10**
  - Dado um bundle gerado de `src/deployment/extensions.pin.json` e apontado em `MHL_BUNDLED_EXTENSIONS`,
  - quando se roda `mhl extension doctor` em `src/agents`,
  - então `mhl.data.sqlite` 1.0.0 aparece válido, de origem `bundled`, e o pin traz o sha256 `6ed87fc2…`.

## Verificação
```sh
mhl extension bundle src/deployment/extensions.pin.json --out "$HOME/.cache/dracarys/extensoes"
export MHL_BUNDLED_EXTENSIONS="$HOME/.cache/dracarys/extensoes"
cd src/agents
mhl lint . && mhl test .
mhl extension doctor
env -i PATH="$PATH" HOME="$HOME" mhl run drogon/validate.mh --env-file /dev/null; echo "exit=$?"
```

## Fora do escopo e pendências
- Os fluxos de cada agente começam a partir da Fase 04.
- A validação na partida em `mhl serve a2a` é feita por `validate.mh` antes do servidor (Fase 07).
- No Windows (`pwsh` e `--env-file NUL`), o código é escrito aqui e homologado na Fase 11.
