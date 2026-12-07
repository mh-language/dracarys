# Glossário de nomes: português → inglês

O código do Dracarys é escrito em inglês, por decisão do usuário de 2026-12-06, para dar ao projeto visibilidade internacional. A regra vale para todo o `src/`:
- identificadores, nomes de arquivos e pastas, comentários e testes;
- mensagens de log e de erro;
- tabelas, colunas e valores do SQLite;
- variáveis de ambiente.

Também vale para os contratos: a API HTTP, os códigos de falha, as skills A2A, as labels, as refs e o contrato da automação. A prosa de `doc/` e de `specs/` continua em português e cita os nomes em inglês. Os nomes dos agentes (Drogon, Three-Eyed Raven, Gendry, Samwell Tarly) não mudam.

Este glossário é a fonte única da correspondência entre os nomes. Antes de criar um nome novo de contrato, como uma variável, uma coluna, um código, uma rota ou uma skill, acrescente-o aqui. O registro do `progresso.md` anterior a 2026-12-06 é histórico e usa os nomes antigos.

Um nome que sai do código continua na sua tabela, com a marca **removido em <data>** e o motivo, para que o registro antigo do `progresso.md` continue legível. Um nome removido não é reaproveitado. Os nomes do agendamento saíram em 2026-12-06, quando o Dracarys deixou de agendar execuções (decisão do usuário): um horário vem de um agendador externo que chama a API. Saíram dos agentes, do banco do Drogon, da imagem e do compose e também da API: o `Execution.origin` do `openapi.yaml` aceita só `manual` e `validation`, e o site deixou de mostrar o `supercronic`.

## Pastas e arquivos

| Português | Inglês |
|---|---|
| `src/agentes/` | `src/agents/` |
| `src/agentes/comum/` | `src/agents/common/` |
| `src/agentes/testes/` (testes de processo e fixtures) | `src/agents/tests/` |
| `src/agentes/operacao/` | `src/agents/operations/` |
| `src/implantacao/` | `src/deployment/` |
| `src/implantacao/extensoes.pin.json` | `src/deployment/extensions.pin.json` |
| `src/implantacao/docker/modelos/<agente>.env.modelo` | `src/deployment/docker/templates/<agent>.env.template` |
| `src/implantacao/docker/modelos/drogon.crontab.modelo` | `src/deployment/docker/templates/drogon.crontab.template`, **removido em 2026-12-06** (sem agendamento) |
| `src/implantacao/windows/modelos/` | `src/deployment/windows/templates/` |
| `src/implantacao/manifesto.json` | `src/deployment/manifest.json` |
| `/opt/dracarys/manifesto-imagem.json` | `/opt/dracarys/image-manifest.json` |
| `src/testes/` (dublês C#) | `src/tests/` |
| `src/testes/GitHubSimulado/` | `src/tests/FakeGitHub/` |
| `src/testes/AplicacaoSimulada/` | `src/tests/FakeTargetApp/` |
| `src/testes/ia-dubles/` | `src/tests/fake-ai/` |
| `src/testes/monorepo-teste/` | `src/tests/test-monorepo/` |
| `src/testes/monorepo-teste/CONTRATO-AUTOMACAO.md` | `src/tests/test-monorepo/AUTOMATION-CONTRACT.md` |
| `src/testes/e2e/compose.teste.yml` | `src/tests/e2e/compose.test.yml` |
| `VARIAVEIS.md` | `VARIABLES.md` |
| `esquema.sql` | `schema.sql` |
| `validar.mh` | `validate.mh` |
| `comum/configuracao.mh` | `common/config.mh` |
| `comum/variaveis.mh` | `common/variables.mh` |
| `comum/banco.mh` | `common/db.mh` |
| `comum/relogio.mh` | `common/clock.mh` |
| `comum/reservas.mh` | `common/reservations.mh` |
| `comum/entregas.mh` | `common/deliveries.mh` |
| `comum/ia.mh` | `common/ai.mh` |
| `comum/automacoes.mh` | `common/automations.mh` |
| `comum/shell.mh`, `git.mh`, `github.mh`, `a2a.mh` | mesmos nomes |
| `drogon/execucao.mh` | `drogon/lib/execution.mh` |
| `drogon/triagem.mh` | `drogon/lib/triage.mh` |
| `drogon/agendador.mh` | `drogon/lib/scheduler.mh`, **removido em 2026-12-06** (sem agendamento) |
| `drogon/versoes.mh` | `drogon/lib/versions.mh` |
| `raven/sincronizacao.mh` | `raven/sync.mh` |
| `raven/a2a-drogon/RegistrarIssue.mh` | `raven/a2a-drogon/RegisterIssue.mh` |
| `raven/a2a-gendry/AbrirPullRequest.mh` | `raven/a2a-gendry/OpenPullRequest.mh` |
| `raven/a2a-samwell/RegistrarRelease.mh` | `raven/a2a-samwell/RegisterRelease.mh`: **removido em 2026-12-06** (migração por pull request); no lugar, `raven/a2a-samwell/OpenPullRequest.mh` |
| `gendry/correcao.mh` | `gendry/lib/fix.mh` |
| `samwell/selecao.mh` | `samwell/lib/selection.mh` |
| `samwell/avaliacao.mh` | `samwell/lib/assessment.mh` |
| `samwell/migracao.mh` | `samwell/lib/migration.mh` |
| `samwell/publicacao.mh` | `samwell/lib/publication.mh` |
| `operacao/verificar.mh` | `operations/verify.mh` |
| `operacao/instalar-windows.mh` | `operations/install-windows.mh` |
| `operacao/desinstalar-windows.mh` | `operations/uninstall-windows.mh` |
| `operacao/empacotar.mh` | `operations/package.mh` |
| Diretório de dados `trabalho/<comando>/` | `work/<command>/` |
| Diretório de dados `candidatas/<id>.tar` | `candidates/<id>.tar` |

## Variáveis de ambiente

| Português | Inglês |
|---|---|
| `DRACARYS_INSTANCIA_ID` | `DRACARYS_INSTANCE_ID` |
| `DRACARYS_DADOS` | `DRACARYS_DATA_DIR` |
| `DRACARYS_MONOREPO_URL`, `DRACARYS_MONOREPO`, `GITHUB_API_URL` | mesmos nomes |
| `DRACARYS_RELOGIO_DESLOCAMENTO` | `DRACARYS_CLOCK_OFFSET` |
| `DRACARYS_MAX_CICLOS` | `DRACARYS_MAX_CYCLES` |
| `DRACARYS_TESTE_*` | `DRACARYS_TEST_*` (`AGENT`, `SCENARIO`, `TIMEOUT`) |
| `DRACARYS_API_BANCO` (API, Fase 02) | `DRACARYS_API_DB` |
| `DRACARYS_API_IDEMPOTENCIA_RETENCAO` (API, Fase 02) | `DRACARYS_API_IDEMPOTENCY_RETENTION` |
| `DROGON_BANCO` | `DROGON_DB` |
| `DROGON_AUTOMACOES_HABILITADAS` | `DROGON_ENABLED_AUTOMATIONS` |
| `DROGON_PERFIS_HABILITADOS` | `DROGON_ENABLED_PROFILES` |
| `DROGON_AGENDADOR_HABILITADO` | `DROGON_SCHEDULER_ENABLED`, **removido em 2026-12-06** (sem agendamento) |
| `DROGON_FUSO` | `DROGON_TIME_ZONE`, **removido em 2026-12-06** (sem agendamento) |
| `DROGON_MAX_TENTATIVAS` | `DROGON_MAX_ATTEMPTS` |
| `DROGON_LIMITE_SIMULTANEAS` | `DROGON_MAX_CONCURRENT` |
| `DROGON_TIMEOUT_TENTATIVA` | `DROGON_ATTEMPT_TIMEOUT` |
| `DROGON_TIMEOUT_CARENCIA` | `DROGON_TIMEOUT_GRACE` |
| `DROGON_TIMEOUT_COMPILACAO` | `DROGON_BUILD_TIMEOUT` |
| `DROGON_FALHAS_REPETIR` | `DROGON_RETRY_FAILURES` |
| `DROGON_FALHAS_ABRIR_ISSUE` | `DROGON_ISSUE_FAILURES` |
| `DROGON_GITHUB_TOKEN`, `DROGON_RAVEN_URL`, `DROGON_RAVEN_TOKEN` | mesmos nomes |
| `RAVEN_BANCO` | `RAVEN_DB` |
| `RAVEN_BRANCH` | mesmo nome |
| `RAVEN_INTERVALO` | `RAVEN_INTERVAL` |
| `RAVEN_FUSO` | `RAVEN_TIME_ZONE` |
| `RAVEN_MAX_TENTATIVAS` | `RAVEN_MAX_ATTEMPTS` |
| `RAVEN_TIMEOUT_TENTATIVA` | `RAVEN_ATTEMPT_TIMEOUT` |
| `RAVEN_FALHAS_REPETIR` | `RAVEN_RETRY_FAILURES` |
| `RAVEN_GITHUB_TOKEN` | mesmo nome |
| `GENDRY_BANCO` | `GENDRY_DB` |
| `GENDRY_AUTOMACOES_HABILITADAS` | `GENDRY_ENABLED_AUTOMATIONS` |
| `GENDRY_BRANCH_BASE` | `GENDRY_BASE_BRANCH` |
| `GENDRY_MAX_TENTATIVAS` | `GENDRY_MAX_ATTEMPTS` |
| `GENDRY_LIMITE_SIMULTANEAS` | `GENDRY_MAX_CONCURRENT` |
| `GENDRY_TIMEOUT_TENTATIVA` | `GENDRY_ATTEMPT_TIMEOUT` |
| `GENDRY_IA_MODO`, `GENDRY_IA_FORNECEDOR`, `GENDRY_IA_MODELO` | `GENDRY_AI_MODE`, `GENDRY_AI_PROVIDER`, `GENDRY_AI_MODEL` |
| `GENDRY_RESERVA_EXPIRACAO` (provisória, Fase 08) | `GENDRY_RESERVATION_TTL` |
| `GENDRY_GITHUB_TOKEN`, `GENDRY_API_URL`, `GENDRY_RAVEN_URL`, `GENDRY_RAVEN_TOKEN` | mesmos nomes |
| `SAMWELL_BANCO` | `SAMWELL_DB` |
| `SAMWELL_HABILITADO` | `SAMWELL_ENABLED` |
| `SAMWELL_HORARIO` | `SAMWELL_DAILY_TIME` |
| `SAMWELL_FUSO` | `SAMWELL_TIME_ZONE` |
| `SAMWELL_AUTOMACOES_ELEGIVEIS` | `SAMWELL_ELIGIBLE_AUTOMATIONS` |
| `SAMWELL_DOTNET_DESTINO` | `SAMWELL_TARGET_DOTNET` |
| `SAMWELL_PERFIS_VALIDACAO` | `SAMWELL_VALIDATION_PROFILES`: **removido em 2026-12-06** (migração por pull request); no lugar, `SAMWELL_TARGET_PROFILE` |
| `SAMWELL_IA_MODO`, `SAMWELL_IA_FORNECEDOR`, `SAMWELL_IA_MODELO` | `SAMWELL_AI_MODE`, `SAMWELL_AI_PROVIDER`, `SAMWELL_AI_MODEL` |
| `SAMWELL_GITHUB_TOKEN`, `SAMWELL_RAVEN_URL`, `SAMWELL_RAVEN_TOKEN` | mesmos nomes |

Os valores de `*_AI_MODE` (`CLI`, `API`) e de `*_AI_PROVIDER` (`claude`, `codex`, `copilot`, `anthropic`, `openai`) não mudam.

## API HTTP (`doc/openapi.yaml`)

| Português | Inglês |
|---|---|
| `POST /v1/execucoes` | `POST /v1/executions` |
| `GET /v1/execucoes/{execucao_id}` | `GET /v1/executions/{execution_id}` |
| `POST /v1/interno/validacoes` | `POST /v1/internal/validations` |
| `solicitarExecucao`, `consultarExecucao`, `solicitarValidacao` | `requestExecution`, `getExecution`, `requestValidation` |
| tag `Execuções` | tag `Executions` |
| `ChaveIdempotencia` (cabeçalho `Idempotency-Key`) | `IdempotencyKey` (o cabeçalho não muda) |
| `ExecucaoAceita`, `RequisicaoMalformada`, `RecursoNaoEncontrado` | `ExecutionAccepted`, `MalformedRequest`, `ResourceNotFound` |
| `ConflitoDeCriacao`, `DadosInvalidos`, `ServicoIndisponivel` | `CreationConflict`, `InvalidData`, `ServiceUnavailable` |
| `AutomacaoId`, `ParametrosAutomacao` | `AutomationId`, `AutomationParameters` |
| `SolicitacaoExecucao`, `SolicitacaoValidacao` | `ExecutionRequest`, `ValidationRequest` |
| `Execucao`, `ResultadoExecucao`, `Problema` | `Execution`, `ExecutionResult`, `Problem` |
| `automacao_id`, `parametros` | `automation_id`, `parameters` |
| `issue_numero`, `versao_candidata_id`, `perfil_id` | `issue_number`, `candidate_version_id`, `profile_id` |
| `origem`: `manual`, `agendada`, `validacao` | `origin`: `manual`, `validation`; `scheduled`: **removido em 2026-12-06** (sem agendamento) |
| `status`: `pendente`, `em_execucao`, `concluida`, `falhou` | `status`: `pending`, `running`, `succeeded`, `failed` |
| `criada_em`, `iniciada_em`, `finalizada_em` | `created_at`, `started_at`, `finished_at` |
| `tentativas`, `versao_executada`, `resultado` | `attempts`, `executed_version`, `result` |
| `resultado.resumo`, `codigo_saida`, `dados`, `issue_url` | `result.summary`, `exit_code`, `data`, `issue_url` |
| `resultado.falha.codigo`, `falha.mensagem` | `result.failure.code`, `failure.message` |
| `Problema.codigo` | `Problem.code` |
| `urn:dracarys:problema:<slug>` | `urn:dracarys:problem:<slug>` |

### Códigos de erro da API

| Português | Inglês |
|---|---|
| `AUTOMACAO_DESABILITADA` | `AUTOMATION_DISABLED` |
| `AUTOMACAO_NAO_ENCONTRADA` | `AUTOMATION_NOT_FOUND` |
| `CONFLITO_IDEMPOTENCIA` | `IDEMPOTENCY_CONFLICT` |
| `CATALOGO_INDISPONIVEL` | `CATALOG_UNAVAILABLE` |
| `PERSISTENCIA_INDISPONIVEL` | `PERSISTENCE_UNAVAILABLE` |
| `PERFIL_INCOMPATIVEL` (na validação interna) | `PROFILE_INCOMPATIBLE` |

Os códigos abaixo nasceram em inglês na Fase 02 (F02-T08), para os erros que a especificação não nomeava. O `type` de todo Problem é `urn:dracarys:problem:` seguido do código em kebab-case, como nos exemplos do OpenAPI: `AUTOMATION_DISABLED` vira `urn:dracarys:problem:automation-disabled`.

| Código | HTTP | Resposta do OpenAPI | Quando |
|---|---|---|---|
| `MALFORMED_REQUEST` | 400 | `MalformedRequest` | O corpo não é um único valor JSON válido (inclui propriedade repetida) ou não pôde ser lido. |
| `INVALID_DATA` | 422 | `InvalidData` | O corpo foge do esquema (campo ausente, vazio, de outro tipo ou a mais), o `Idempotency-Key` não tem de 1 a 128 caracteres, o `candidate_version_id` não serve como nome de arquivo ou o `execution_id` não é UUID. |
| `EXECUTION_NOT_FOUND` | 404 | `ResourceNotFound` | Não há comando com o `execution_id` consultado. |
| `CANDIDATE_NOT_FOUND` | 404 | `ResourceNotFound` | Não existe `DRACARYS_DATA_DIR/candidates/<candidate_version_id>.tar` na instância. |
| `INTERNAL_ERROR` | 500 | — | Falha inesperada da API. A resposta não traz dados internos; o log guarda a exceção. |

## Banco do Drogon (fonte do contrato com a API)

| Português | Inglês |
|---|---|
| tabelas `perfil`, `automacao`, `catalogo`, `comando`, `tentativa`, `entrega` | `profile`, `automation`, `catalog`, `command`, `attempt`, `delivery` |
| `comando.operacao`: `execucoes`, `validacoes` | `command.operation`: `executions`, `validations` |
| `comando`: `automacao_id`, `origem`, `parametros` | `command`: `automation_id`, `origin`, `parameters` |
| `chave_idempotencia`, `hash_conteudo`, `chave_expira_em` | `idempotency_key`, `content_hash`, `key_expires_at` |
| `criada_em`, `iniciada_em`, `finalizada_em`, `reservado_ate` | `created_at`, `started_at`, `finished_at`, `reserved_until` |
| `tentativas`, `versao_executada`, `versao_candidata_id`, `perfil_id`, `issue_numero` | `attempts`, `executed_version`, `candidate_version_id`, `profile_id`, `issue_number` |
| `resultado`, `classificacao_falha`, `agenda_chave` | `result`, `failure_class`; `schedule_key`: **removido em 2026-12-06** (sem agendamento) |
| `tentativa`: `comando_id`, `numero`, `terminada_em`, `desfecho`, `codigo_falha`, `mensagem`, `codigo_saida` | `attempt`: `command_id`, `number`, `ended_at`, `outcome`, `failure_code`, `message`, `exit_code` |
| `perfil`: `so`, `versao_so`, `arquitetura`, `ferramenta_compilacao`, `requer_desktop`, `definicao`, `habilitado` | `profile`: `os`, `os_version`, `architecture`, `build_tool`, `requires_desktop`, `definition`, `enabled` |
| `automacao`: `tipo`, `caminho`, `manifesto`, `habilitada`, `versao_origem` | `automation`: `kind`, `path`, `manifest`, `enabled`, `source_version` |
| `catalogo`: `commit_sha`, `carregado_em` | `catalog`: `commit_sha`, `loaded_at` |

## Bancos do Raven, do Gendry e do Samwell

| Português | Inglês |
|---|---|
| Raven: `sincronizacao`, `notificacao`, `vinculo_issue_execucao`, `pull_request`, `release` | `sync_run`, `notification`, `issue_execution_link`, `pull_request`; `release`: **removido em 2026-12-06** (migração por pull request) |
| Gendry: `issue`, `tentativa_correcao`, `candidata`, `validacao`, `encaminhamento`, `entrega` | `issue`, `fix_attempt`, `candidate`, `validation`, `handoff`, `delivery` |
| Samwell: `ciclo`, `dependencia_avaliada`, `tentativa_ciclo`, `validacao_migracao`, `publicacao`, `entrega` | `cycle`, `assessed_dependency`, `cycle_attempt`, `migration_validation`, `publication`, `delivery` (`migration_validation` e `publication` são revistas na F09-T01, com a migração por pull request) |
| status de `entrega`: `pendente`, `enviada`, `terminal` | status de `delivery`: `pending`, `sent`, `terminal` |

As colunas, os índices e os demais valores dessas tabelas seguem a seção "Nomes completados na tradução do código".

## Códigos de falha e triagem

| Português | Inglês |
|---|---|
| `ELEMENTO_AUSENTE` | `ELEMENT_NOT_FOUND` |
| `APLICACAO_INDISPONIVEL` | `APPLICATION_UNAVAILABLE` |
| `TIMEOUT` | mesmo nome |
| `TIMEOUT_ALVO` | `TARGET_TIMEOUT` |
| `COMPILACAO` | `BUILD_FAILED` |
| `PERFIL_INCOMPATIVEL` | `PROFILE_INCOMPATIBLE` |
| `INTERROMPIDA` | `INTERRUPTED` |
| `GIT_TRANSITORIO`, `GIT_PERMANENTE` | `GIT_TRANSIENT`, `GIT_PERMANENT` |
| `AUTOMACAO_INEXISTENTE` | `AUTOMATION_UNKNOWN` |
| `AUTOMACAO_AUSENTE` | `AUTOMATION_ID_MISSING` |
| `AMBIENTE_VALIDACAO_INDISPONIVEL` | `VALIDATION_ENVIRONMENT_UNAVAILABLE`: **removido em 2026-12-06** (migração por pull request) |
| `DIVERGENCIA` | `DIVERGENCE`: **removido em 2026-12-06** (migração por pull request) |
| classificação: `transitoria`, `corrigivel`, `sem_acao` | `transient`, `fixable`, `no_action` |

## Contrato da automação e monorepo

| Português | Inglês |
|---|---|
| `--dracarys-parametros <arq>`, `--dracarys-resultado <arq>` | `--dracarys-parameters <file>`, `--dracarys-result <file>` |
| arquivo de resultado: `resumo`, `dados`, `falha.codigo`, `falha.mensagem` | `summary`, `data`, `failure.code`, `failure.message` |
| `automacoes/<id>/dracarys.json` | `automations/<id>/dracarys.json` (organização do monorepo de teste; desde 2026-12-06, o caminho do manifesto vem do índice `dracarys.json` da raiz) |
| `perfis/<id>.json` | `profiles/<id>.json` (idem: o caminho do perfil vem do índice) |
| campos do `dracarys.json`: `id`, `tipo` (`console`, `winforms`), `perfil`, `projeto`, `argumentos`, `resultado` | `id`, `kind` (`console`, `winforms`), `profile`, `project`, `arguments`, `result` |
| campos de `profiles/<id>.json`: `so`, `versao_so`, `arquitetura`, `runtime`, `sdk`, `ferramenta_compilacao`, `requer_desktop`, `dependencias` | `os`, `os_version`, `architecture`, `runtime`, `sdk`, `build_tool`, `requires_desktop`, `dependencies` |
| `DRACARYS_ALVO_URL` (URL da aplicação-alvo lida pelas automações de referência) | `DRACARYS_TARGET_URL` |
| `extrair-pedidos`, `extrair-pedidos-winforms`, `extrair-pedidos-auditoria` | `extract-orders`, `extract-orders-winforms`, `extract-orders-audit` |
| parâmetro `data_referencia` | `reference_date` |
| tabela `pedidos` (`id="pedidos"`, `pedidos-v2`) | `orders` (`id="orders"`, `orders-v2`) |
| `pedido_id`, `data`, `valor_centavos` | `order_id`, `date`, `amount_cents` |
| resultado `pedido_ids`, `total_pedidos`, `valor_total_centavos` | `order_ids`, `total_orders`, `total_amount_cents` |

## A2A

| Português | Inglês |
|---|---|
| skill `RegistrarIssue` → `registrada` | `RegisterIssue` → `registered` |
| skill `AbrirPullRequest` → `aberto` ou `revalidar` | `OpenPullRequest` → `opened` or `revalidate` |
| skill `RegistrarRelease` → `pendente` ou `consumida` | `RegisterRelease` → `pending` or `consumed`: **removido em 2026-12-06** (migração por pull request); o Samwell usa `OpenPullRequest` |
| campo `notificacao_id` | `notification_id` |

## GitHub

| Português | Inglês |
|---|---|
| labels `dracarys:correcao`, `dracarys:em-andamento`, `dracarys:em-revisao` | `dracarys:fix`, `dracarys:in-progress`, `dracarys:in-review` |
| `refs/dracarys/disponivel` | `refs/dracarys/available` |
| `refs/dracarys/catalogo/<automacao>/<versao>` | `refs/dracarys/catalog/<automation>/<version>`: **removido em 2026-12-06** (migração por pull request) |
| `refs/dracarys/reservas/issue-<n>` | `refs/dracarys/reservations/issue-<n>` |
| `refs/dracarys/migracao/<AAAA-MM-DD>` | `refs/dracarys/migration/<YYYY-MM-DD>` |
| `refs/dracarys/migracao-bloqueios/<automacao>/<commit>` | `refs/dracarys/migration-blocks/<automation>/<commit>` |
| issue: seção `Dados da falha` | `Failure data` |
| issue: `automacao_id`, `execucao_id`, `versao_executada`, `codigo_falha` | `automation_id`, `execution_id`, `executed_version`, `failure_code` |
| issue: `Como reproduzir`, `Resultado observado`, `Resultado esperado` | `How to reproduce`, `Observed result`, `Expected result` |

## Mensagens

| Português | Inglês |
|---|---|
| `configuração inválida na partida: …` | `invalid configuration at startup: …` |
| `<NOME>: ausente` | `<NAME>: missing` |
| `<NOME>: formato esperado: …` | `<NAME>: expected format: …` |
| `<NOME>: credencial embutida na URL não é aceita` (Fase 04) | `<NAME>: credentials embedded in the URL are not accepted` |
| `monorepo indisponível para execução` (Fase 04, `sync_run.error`) | `monorepo unavailable for execution` |

## Fixtures de teste (`doc/fixtures-de-teste.md`)

| Português | Inglês |
|---|---|
| aplicação: `layout-original`, `layout-alterado`, `indisponivel`, `lenta-controlada`, `timeout-persistente` | `original-layout`, `changed-layout`, `unavailable`, `controlled-slow`, `persistent-timeout` |
| git: `clone-sucesso`, `remoto-sem-mudanca`, `remoto-atualizado` | `clone-success`, `remote-unchanged`, `remote-updated` |
| git: `fetch-falha`, `pull-falha`, `clone-falha`, `git-transitorio` | `fetch-failure`, `pull-failure`, `clone-failure`, `git-transient` |
| chaves `relogio`: `antes_do_disparo`, `disparo`, `fuso` | `clock`: `before_trigger`, `trigger`, `time_zone`, **removido em 2026-12-06** (sem agendamento), com EX-03 e EX-04 |
| chaves `instancia`: `automacoes_habilitadas`, `agendador_ativo`, `agenda` (`frequencia: diaria`, `horario_local`) | `instance`: `enabled_automations`; `scheduler_enabled` e `schedule` (`frequency: daily`, `local_time`): **removido em 2026-12-06** (sem agendamento), com EX-03 e EX-04 |
| `instancia`: `limite_execucoes_simultaneas`, `maximo_tentativas`, `timeout_por_tentativa_segundos` | `max_concurrent_executions`, `max_attempts`, `attempt_timeout_seconds` |
| `monitor`: `branch`, `maximo_tentativas` | `monitor`: `branch`, `max_attempts` |
| `corretor`: `branch_base`, `limite_correcoes_simultaneas`, `maximo_tentativas` | `fixer`: `base_branch`, `max_concurrent_fixes`, `max_attempts` |
| `politica_de_teste`: `execucao` (`repetir`, `abrir_issue`), `monitor` (`repetir`), `fornecedor_ia` (`repetir_http`) | `test_policy`: `execution` (`retry`, `open_issue`), `monitor` (`retry`), `ai_provider` (`retry_http`) |
| issue: título `Extrair pedidos falha após alteração no seletor da tabela` | `Extract orders fails after the table selector changed` |
| `automacoes/extrair-pedidos/Seletores.cs`, `Seletores.EhGradePedidos` | `automations/extract-orders/Selectors.cs`, `Selectors.IsOrdersGrid` |
| issues: `automacao-inexistente`; instâncias `corretor-a`, `corretor-b` | `unknown-automation`; `fixer-a`, `fixer-b` |
| branch `corrigir/42-extrair-pedidos`; candidata `candidata-42-01` | `fix/42-extract-orders`; `candidate-42-01` |
| IA: `cli-sucesso`, `api-sucesso`, `fornecedor-chave-invalida`, `fornecedor-indisponivel` | `cli-success`, `api-success`, `provider-invalid-key`, `provider-unavailable` |
| migração: `winforms-conversivel`, `winforms-com-interacao`, `dependencia-incompativel` | `winforms-convertible`, `winforms-interactive`, `incompatible-dependency` |
| migração: `publicacao-interrompida`, `resultado-divergente`, `duas-elegiveis`, `historico-migracao` | `interrupted-publication`, `two-eligible`, `migration-history`; `divergent-result`: **removido em 2026-12-06** (migração por pull request) |

## Nomes previstos nos specs das próximas fases

Os specs das fases ainda não implementadas citam estes nomes de contrato. Quem implementar a fase usa estes nomes ou registra aqui a mudança.

| Português | Inglês |
|---|---|
| `src/testes/FornecedorIaSimulado/` (Fase 03) | `src/tests/FakeAiProvider/` |
| `src/testes/ia-dubles/cli-simulado.mh` | `src/tests/fake-ai/fake-cli.mh` |
| `src/testes/Dracarys.Testes.Dubles.Tests/`, `src/testes/TelaPedidosWinForms/`, `monorepo-teste/construir.mh` | `src/tests/Dracarys.Fakes.Tests/`, `src/tests/OrdersScreenWinForms/`, `test-monorepo/build.mh` |
| hosts do compose de teste: `githubsimulado`, `aplicacaosimulada`, `fornecedoriasimulado` | `fake-github`, `fake-target-app`, `fake-ai-provider` |
| controle dos dublês: `/_controle`, `modo`, `estado`, `layout {original\|alterado}`, `chave-invalida` | `/_control`, `mode`, `state`, `layout {original\|changed}`, `invalid-key` |
| controle dos dublês: `barreira/liberar`, `barreira` (`recebeu_primeira`), `reiniciar`, `falhas` | `barrier/release`, `barrier` (`received_first`), `reset`, `faults` |
| serviços do compose: `raven-sinc`, `validar-<agente>`; `gateway-nginx.exemplo.conf` | `raven-sync`, `validate-<agent>`; `gateway-nginx.example.conf` |
| Raven: `Sinc.sincronizar(cfg)`; Drogon: `trabalho/<comando>/fonte`; A2A: `interpretar(resposta)`, `processar` | `Sync.synchronize(cfg)` (não `run`, que o MHL 3.1.0 não aceita como método de tool), em `raven/lib/sync-tools.mh`; `work/<command>/source`; `interpret(response)`, `process` |
| testes E2E: `execucao.test.mh`, `sincronizacao.test.mh`, `correcao.test.mh`, `migracao.test.mh`, `implantacao.test.mh`, `agendamento.test.mh` | `execution.test.mh`, `sync.test.mh`, `fix.test.mh`, `migration.test.mh`, `deployment.test.mh`; `scheduling.test.mh`: **removido em 2026-12-06** (sem agendamento) |
| Raven: `Sinc.estado_copia(dir)` → `ausente`, `valida`, `corrompida`; `Sinc.versao_disponivel(dir)` | `Sync.copy_state(dir)` → `missing`, `valid`, `corrupt`; `Sync.available_version(dir)` |
| entrada do ciclo do Drogon `automacao` (`--input automacao=<id>`) | `automation` (`--input automation=<id>`), entrada de `drogon/enqueue.mh`, **removido em 2026-12-06** (sem agendamento) |
| `agenda_chave = <automacao>@<AAAA-MM-DDTHH:MM local>` | `schedule_key = <automation>@<YYYY-MM-DDTHH:MM local>`, **removido em 2026-12-06** (sem agendamento) |
| `Agendador.disparo(pedido)` → `registrar`, `ignorar_desabilitado`, `ignorar_automacao` | `Scheduler.trigger(request)` → `record`, `skip_disabled`, `skip_automation`, **removido em 2026-12-06** (sem agendamento) |
| `common/a2a.mh`: `enviar(destino, skill, entrada, id_notificacao)`, `consultar(destino, tarefa)` | `send(target, skill, input, notification_id)`, `get_task(target, task)` |
| entrada de `OpenPullRequest`: `id_notificacao`, `branch_origem`, `branch_destino`, `commit_validado`, `descricao`, `verificacoes` | `notification_id`, `source_branch`, `target_branch`, `validated_commit`, `description`, `checks` |
| conteúdo da reserva do Gendry: `{instancia, reservada_em, renovada_em, estado, pr?}` | `{instance, reserved_at, renewed_at, state, pr?}` |
| conteúdo da reserva do Samwell: `{instancia, automacao_id, commit_origem, destino, reservado_em}` | `{instance, automation_id, source_commit, target_framework, reserved_at}` |
| label `dracarys:correcao-falhou` (Fase 08) | `dracarys:fix-failed` |
| `DROGON_VERSOES_MIGRADAS` (opção provisória da F09-T06) | `DROGON_MIGRATED_VERSIONS`: **removido em 2026-12-06** (migração por pull request) |
| diretórios de dados `migracao/<ciclo>/`; Windows `C:\Dracarys\{bin,dados,config,logs}` | `migration/<cycle>/`; `C:\Dracarys\{bin,data,config,logs}` |
| `src/implantacao/INSTALACAO.md`; `dracarys-<versão>.zip` | `src/deployment/INSTALL.md`; `dracarys-<version>.zip` |
| entradas: `instalar-windows.mh` `simular`; `desinstalar-windows.mh` `remover_dados`; `construir.mh` `destino` | `install-windows.mh` `simulate`; `uninstall-windows.mh` `remove_data`; `build.mh` `target` |
| mensagem `PERFIL_INCOMPATIVEL: sessão de desktop indisponível` | `PROFILE_INCOMPATIBLE: desktop session unavailable` |
| `DRACARYS_VERIFICAR_ALVOS` (Fase 10, aplicações-alvo conferidas por `verify.mh`) | `DRACARYS_VERIFY_TARGETS` |

## Nomes completados na tradução do código

Quem traduz o código registra aqui:
- os módulos MHL (tools, tipos e enums exportados);
- as colunas, os índices e os valores dos bancos do Raven, do Gendry e do Samwell;
- os desfechos de `attempt.outcome`.

| Português | Inglês |
|---|---|
| `Configuracao` (`common/config.mh`) | `Config` |
| `Configuracao.texto`, `inteiro`, `duracao`, `booleano`, `conjunto`, `lista`, `horario`, `fuso`, `url`, `formato`, `credencial`, `opcional` | `Config.text`, `integer`, `duration`, `boolean`, `choice`, `list`, `time_of_day`, `time_zone`, `url`, `pattern`, `credential`, `optional` |
| `Configuracao.exigir_valida`, `problemas`, `problema`, `ler`, `nomes` | `Config.require_valid`, `problems`, `problem`, `read`, `names` |
| `Configuracao.para_inteiro`, `para_booleano`, `para_lista`, `para_segundos` | `Config.to_integer`, `to_boolean`, `to_list`, `to_seconds` |
| tipo `Variavel`: `nome`, `tipo`, `obrigatoria`, `padrao`, `sensivel`, `minimo`, `valores`, `descricao` | `Variable`: `name`, `kind`, `required`, `default`, `sensitive`, `min`, `values`, `description` |
| enum `TipoVariavel`: `Texto`, `Inteiro`, `Duracao`, `Booleano`, `Conjunto`, `Lista`, `Horario`, `Fuso`, `Url`, `Formato` | `VariableKind`: `Text`, `Integer`, `Duration`, `Boolean`, `Choice`, `List`, `TimeOfDay`, `TimeZone`, `Url`, `Pattern` |
| `VariaveisComuns.declaracao`, `caminho`, `identificador`, `repositorio`, `credencial` (`common/variables.mh`) | `CommonVariables.declaration`, `absolute_path`, `identifier`, `repository`, `credential` |
| `ConfiguracaoDrogon`, `ConfiguracaoRaven`, `ConfiguracaoGendry`, `ConfiguracaoSamwell` (`declaracao`, `problemas`) | `DrogonConfig`, `RavenConfig`, `GendryConfig`, `SamwellConfig` (`declaration`, `problems`) |
| workflows `ValidarDrogon`, `ValidarRaven`, `ValidarGendry`, `ValidarSamwell`; step `Validar` | `ValidateDrogon`, `ValidateRaven`, `ValidateGendry`, `ValidateSamwell`; step `Validate` |
| `Shell.exigir`, `Shell.tentar` | `Shell.must_run`, `Shell.try_run` |
| `Shell.trecho`, `resumo`, `trecho_final`, `timeout_de`, `resolver_timeout`, `descrever` | `Shell.excerpt`, `summary`, `tail`, `timeout_from`, `resolve_timeout`, `describe_command` |
| tipo `OpcoesShell`: `cwd`, `timeout`, `timeout_variavel`, `sensivel` | `ShellOptions`: `cwd`, `timeout`, `timeout_variable`, `sensitive` |
| tipo `ResultadoShell`: `stdout`, `stderr`, `exit_code`, `falha` | `ShellResult`: `stdout`, `stderr`, `exit_code`, `failure` |
| códigos internos do Shell: `TIMEOUT` (-1), `EXECUTAVEL_INEXISTENTE` (-2), `CWD_INEXISTENTE` (-3), `FALHA_AO_INICIAR` (-4) | `TIMEOUT`, `EXECUTABLE_NOT_FOUND`, `CWD_NOT_FOUND`, `START_FAILED` |
| `Git.clonar`, `buscar`, `atualizar`, `sha`, `sha_remoto`, `atualizar_ref`, `materializar`, `publicar` | `Git.clone`, `fetch`, `pull`, `sha`, `remote_sha`, `update_ref`, `materialize`, `push` |
| `Git.classificar`, `classificacao`, `ajudante`, `argv_remoto` | `Git.classify`, `classification`, `credential_helper`, `remote_argv` |
| tipo `Repositorio`: `dir`, `credencial`, `timeout_variavel`, `timeout` | `Repository`: `dir`, `credential`, `timeout_variable`, `timeout` |
| tipo `OpcoesPublicacao`: `lease`, `remoto` | `PushOptions`: `lease`, `remote` |
| tipo `ResultadoPublicacao`: `aceito`, `motivo` | `PushResult`: `accepted`, `reason` |
| `Banco` (`common/db.mh`) | `Db` |
| `Banco.abrir`, `abrir_teste`, `caminho`, `arquivo_teste`, `aplicar_esquema`, `ativar_wal`, `modo_diario` | `Db.open`, `open_test`, `path`, `test_file`, `apply_schema`, `enable_wal`, `journal_mode` |
| `Banco.agora`, `objetos` (`tipo`, `nome`), `lista_json`, `lista`, `em_lista` | `Db.now`, `objects` (`type`, `name`), `json_list`, `list`, `in_list` |
| enum `Agente` (`Drogon`, `Raven`, `Gendry`, `Samwell`); `extension data Sqlite` | `Agent` (mesmos valores); `Sqlite` (mesmo nome) |
| banco de teste `.mhl/test-tmp/banco/agentes.db` | `.mhl/test-tmp/db/agents.db`; desde o MHL 3.1.0, um arquivo por agente, `.mhl/test-tmp/db/<agent>.db` |
| `Relogio` (`common/clock.mh`): `agora_utc`, `deslocar`, `epoca`, `hora_local`, `fuso_valido` | `Clock`: `now_utc`, `shift`, `epoch`, `local_time`, `is_valid_time_zone` (`epoch` saiu com o MHL 3.1.0) |
| tipo `HoraLocal`: `data`, `hora`, `segundo` | `LocalTime`: `date`, `time`, `second` |
| apoio aos testes: `Apoio` (`raiz_agentes`, `temporario`, `descartar`, `rodar_mhl`, `rodar_mhl_isolado`, `arquivos`, `ocorrencias`) | `TestSupport` (`agents_root`, `temp_dir`, `discard`, `run_mhl`, `run_mhl_isolated`, `files`, `occurrences`) |
| apoio aos testes: `ConfiguracoesDeTeste` (`sem`, `com`, `procurados`, `obrigatorias`) e `Esquemas` (`recriar`, `inserir`, `erro`, `recusas_divergentes`, `previstos`) | `TestConfigs` (`without`, `with_value`, `searched_values`, `required`) e `Schemas` (`recreate`, `insert`, `error`, `divergent_rejections`, `expected`) |
| `DRACARYS_TESTE_CENARIO`: `sem_abrir`, `trocar` | `DRACARYS_TEST_SCENARIO`: `no_open`, `switch` |
| marcadores do DDL comum: `-- início: entrega`, `-- fim: entrega` | `-- begin: delivery`, `-- end: delivery` |
| marcador de parâmetro `{data_local}` | `{local_date}`, **removido em 2026-12-06** (sem agendamento) |
| automação de exemplo `extrair-pedidos-legado` | `extract-orders-legacy` |
| Drogon, restrições de `command`: `comando_operacao`, `comando_origem`, `comando_origem_da_operacao`, `comando_status`, `comando_parametros`, `comando_chave`, `comando_tentativas`, `comando_reserva` | `command_operation`, `command_origin`, `command_origin_of_operation`, `command_status`, `command_parameters`, `command_key`, `command_attempts`, `command_reservation` |
| Drogon, restrições de `command`: `comando_terminal`, `comando_resultado`, `comando_falha`, `comando_validacao`, `comando_issue`, `comando_classificacao`, `comando_agenda`, `comando_datas` | `command_terminal`, `command_result`, `command_failure`, `command_validation`, `command_issue`, `command_failure_class`, `command_dates`; `command_schedule`: **removido em 2026-12-06** (sem agendamento) |
| Drogon, índices: `comando_fila`, `comando_prazo`, `comando_idempotencia`, `comando_agenda_chave` | `command_queue`, `command_deadline`, `command_idempotency`; `command_schedule_key`: **removido em 2026-12-06** (sem agendamento) |
| desfechos de `attempt.outcome`: `concluida`, `falhou`, `interrompida` | `succeeded`, `failed`, `interrupted` |
| `delivery` (Drogon, Gendry, Samwell): `id_notificacao`, `operacao`, `payload`, `status`, `tarefa_a2a`, `tentativas`, `resposta`, `erro`, `criada_em`, `atualizada_em` | `notification_id`, `operation`, `payload`, `status`, `a2a_task`, `attempts`, `response`, `error`, `created_at`, `updated_at` |
| `delivery.operation`: `RegistrarIssue`, `AbrirPullRequest`, `RegistrarRelease`; índice `entrega_status` | `RegisterIssue`, `OpenPullRequest`, `RegisterRelease` (este sai na F09-T01, com a migração por pull request); `delivery_status` |
| Raven, `sync_run`: `iniciada_em`, `terminada_em`, `status`, `branch`, `commit_sha`, `operacao_falha`, `erro`, `tentativas` | `started_at`, `ended_at`, `status`, `branch`, `commit_sha`, `failed_operation`, `error`, `attempts` |
| Raven, `sync_run.status`: `em_andamento`, `concluida`, `falhou`; índice `sincronizacao_status` | `in_progress`, `succeeded`, `failed`; `sync_run_status` |
| Raven, `notification`: `id_notificacao`, `remetente`, `operacao`, `payload`, `status`, `resposta`, `recebida_em`, `atualizada_em` | `notification_id`, `sender`, `operation`, `payload`, `status`, `response`, `received_at`, `updated_at` |
| Raven, `notification.status`: `recebida`, `registrada`, `aberto`, `revalidar`, `pendente`, `consumida` | `received`, `registered`, `opened`, `revalidate`, `pending`, `consumed` |
| Raven, `notification.sender`: `drogon`, `gendry`, `samwell`; restrições `notificacao_remetente`, `notificacao_status`; índice `notificacao_operacao` | mesmos valores; `notification_sender`, `notification_status`; `notification_operation` |
| Raven, `issue_execution_link`: `monorepo`, `issue_numero`, `execucao_id`, `id_notificacao`, `registrado_em`; índice `vinculo_issue_execucao_execucao` | `monorepo`, `issue_number`, `execution_id`, `notification_id`, `registered_at`; `issue_execution_link_execution` |
| Raven, `pull_request`: `monorepo`, `numero`, `url`, `issue_numero`, `branch_origem`, `branch_destino`, `commit_validado`, `id_notificacao`, `registrado_em` | `monorepo`, `number`, `url`, `issue_number`, `source_branch`, `target_branch`, `validated_commit`, `notification_id`, `registered_at` |
| Raven, índices de `pull_request`: `pull_request_candidata`, `pull_request_issue` | `pull_request_candidate`, `pull_request_issue` |
| Raven, `release`: `release_id`, `automacao_id`, `tag`, `commit_sha`, `versao`, `manifesto`, `status`, `tentativas`, `erro`, `id_notificacao`, `registrada_em`, `consumida_em` | `release_id`, `automation_id`, `tag`, `commit_sha`, `version`, `manifest`, `status`, `attempts`, `error`, `notification_id`, `registered_at`, `consumed_at` |
| Raven, `release.status`: `pendente`, `consumida`; índices `release_tag`, `release_status` | `pending`, `consumed`; mesmos nomes. A tabela `release` e seus nomes: **removido em 2026-12-06** (migração por pull request) |
| Gendry, `issue`: `numero`, `automacao_id`, `execucao_id`, `versao_executada`, `codigo_falha`, `dados`, `estado`, `problema`, `lida_em`, `atualizada_em` | `number`, `automation_id`, `execution_id`, `executed_version`, `failure_code`, `data`, `state`, `problem`, `read_at`, `updated_at` |
| Gendry, `issue.state`: `nova`, `ignorada`, `dados_insuficientes`, `em_andamento`, `em_revisao`, `falhou`; índice `issue_estado` | `new`, `ignored`, `insufficient_data`, `in_progress`, `in_review`, `failed`; `issue_state` |
| Gendry, `issue.problem`: `CAMPO_AUSENTE:<nome>` | `FIELD_MISSING:<name>` |
| Gendry, `fix_attempt`: `issue_numero`, `numero`, `instancia`, `etapa`, `branch`, `fornecedor_ia`, `iniciada_em`, `atualizada_em`, `terminada_em`, `desfecho`, `codigo_falha`, `mensagem`, `detalhes` | `issue_number`, `number`, `instance`, `stage`, `branch`, `ai_provider`, `started_at`, `updated_at`, `ended_at`, `outcome`, `failure_code`, `message`, `details` |
| Gendry, `fix_attempt.stage`: `reserva`, `branch`, `ia`, `verificacao`, `candidata`, `validacao`, `publicacao`, `encaminhamento` | `reservation`, `branch`, `ai`, `verification`, `candidate`, `validation`, `publication`, `handoff` |
| Gendry, `fix_attempt.outcome`: `encaminhada`, `falhou`, `interrompida`; índice `tentativa_correcao_aberta` | `handed_off`, `failed`, `interrupted`; `fix_attempt_open` |
| Gendry, branch de correção `corrigir/<n>-<automacao>` | `fix/<n>-<automation>` |
| Gendry, `candidate`: `id` (`candidata-<issue>-<tentativa>`), `issue_numero`, `tentativa`, `automacao_id`, `perfil_id`, `branch`, `commit_sha`, `arquivo`, `criada_em` | `id` (`candidate-<issue>-<attempt>`), `issue_number`, `attempt`, `automation_id`, `profile_id`, `branch`, `commit_sha`, `file`, `created_at` |
| Gendry, índice `candidata_tentativa` | `candidate_attempt` |
| Gendry, `validation`: `chave_idempotencia`, `candidata_id`, `execucao_id`, `status`, `resultado`, `solicitada_em`, `atualizada_em` | `idempotency_key`, `candidate_id`, `execution_id`, `status`, `result`, `requested_at`, `updated_at` |
| Gendry, `validation.status`: `solicitada`, `pendente`, `em_execucao`, `concluida`, `falhou`; índices `validacao_execucao`, `validacao_candidata` | `requested`, `pending`, `running`, `succeeded`, `failed`; `validation_execution`, `validation_candidate` |
| Gendry, `handoff`: `id_notificacao`, `issue_numero`, `candidata_id`, `branch_origem`, `branch_destino`, `commit_validado`, `status`, `pr_numero`, `pr_url`, `solicitado_em`, `atualizado_em` | `notification_id`, `issue_number`, `candidate_id`, `source_branch`, `target_branch`, `validated_commit`, `status`, `pr_number`, `pr_url`, `requested_at`, `updated_at` |
| Gendry, `handoff.status`: `pendente`, `aberto`, `revalidar`; índice `encaminhamento_issue` | `pending`, `opened`, `revalidate`; `handoff_issue` |
| Samwell, `cycle`: `id`, `monorepo`, `data_local`, `automacao_id`, `commit_origem`, `destino`, `instancia`, `status`, `desfecho`, `decisao_tipo`, `justificativa`, `evidencias`, `iniciado_em`, `atualizado_em`, `encerrado_em` | `id`, `monorepo`, `local_date`, `automation_id`, `source_commit`, `target_framework`, `instance`, `status`, `outcome`, `decision_kind`, `justification`, `evidence`, `started_at`, `updated_at`, `closed_at` |
| Samwell, `cycle.status`: `em_andamento`, `encerrado`; `cycle.outcome`: `publicada`, `bloqueada`, `falhou`, `sem_candidata` | `in_progress`, `closed`; `published`, `blocked`, `failed`, `no_candidate` |
| Samwell, `cycle.decision_kind`: `console`, `winforms`; índices `ciclo_data`, `ciclo_automacao` | mesmos valores; `cycle_date`, `cycle_automation` |
| Samwell, `assessed_dependency`: `ciclo_id`, `tipo`, `nome`, `versao`, `compatibilidade`, `substituicao`, `detalhe`, `avaliada_em` | `cycle_id`, `kind`, `name`, `version`, `compatibility`, `replacement`, `detail`, `assessed_at` |
| Samwell, `assessed_dependency.kind`: `projeto`, `pacote`, `referencia`, `nativa`, `com`, `api_windows`, `arquitetura`, `desktop` | `project`, `package`, `reference`, `native`, `com`, `windows_api`, `architecture`, `desktop` |
| Samwell, `assessed_dependency.compatibility`: `compativel`, `substituivel`, `bloqueio` | `compatible`, `replaceable`, `blocking` |
| Samwell, `cycle_attempt`: `ciclo_id`, `numero`, `instancia`, `etapa`, `iniciada_em`, `terminada_em`, `desfecho`, `codigo_falha`, `mensagem` | `cycle_id`, `number`, `instance`, `stage`, `started_at`, `ended_at`, `outcome`, `failure_code`, `message` |
| Samwell, `cycle_attempt.stage`: `selecao`, `avaliacao`, `migracao`, `validacao`, `publicacao`, `notificacao` | `selection`, `assessment`, `migration`, `validation`, `publication`, `notification` |
| Samwell, `cycle_attempt.outcome`: `concluida`, `falhou`, `interrompida` | `succeeded`, `failed`, `interrupted` |
| Samwell, `migration_validation`: `id`, `ciclo_id`, `perfil_id`, `iniciada_em`, `terminada_em`, `resultado`, `codigo`, `resultado_origem`, `resultado_candidata`, `detalhes` | `id`, `cycle_id`, `profile_id`, `started_at`, `ended_at`, `result`, `code`, `source_result`, `candidate_result`, `details` |
| Samwell, `migration_validation.result`: `aprovada`, `divergente`, `indisponivel`, `falhou`; índice `validacao_migracao_ciclo` | `approved`, `divergent`, `unavailable`, `failed`; `migration_validation_cycle` |
| Samwell, `publication`: `ciclo_id`, `automacao_id`, `versao`, `commit_origem`, `commit_destino`, `destino`, `branch`, `tag`, `manifesto`, `release_id`, `release_url`, `id_notificacao`, `confirmacao`, `publicada_em`, `confirmada_em` | `cycle_id`, `automation_id`, `version`, `source_commit`, `target_commit`, `target_framework`, `branch`, `tag`, `manifest`, `release_id`, `release_url`, `notification_id`, `confirmation`, `published_at`, `confirmed_at` |
| Samwell, `publication.confirmation`: `pendente`, `consumida`; índices `publicacao_tag`, `publicacao_automacao` | `pending`, `consumed`; `publication_tag`, `publication_automation` |
| Samwell, branch e tag de migração `migracao/<automacao>/<versao>` | `migration/<automation>/<version>`: **removido em 2026-12-06** (migração por pull request); no lugar, a branch `migration/<automation>/<commit>`, sem tag. As tabelas `migration_validation` e `publication` acima são revistas na F09-T01. |

## Nomes acrescentados na adoção do MHL 3.1.0

Nomes criados em 2026-12-06, quando o código passou ao MHL 3.1.0 e ao `mhl.data.sqlite` 1.0.1. Não têm forma em português, porque nasceram em inglês.

| Nome | Onde | O que é |
|---|---|---|
| `ShellOptions.env_keep` | `common/shell.mh` | Credenciais que a chamada mantém no ambiente do processo filho. Cada nome precisa estar na lista de credenciais. |
| `CommonVariables.credential_names()` | `common/variables.mh` | Lista única das credenciais removidas do ambiente dos processos filhos. |
| `Shell.removed_credentials(keep)`, `Shell.from_result(r, timeout)` | `common/shell.mh` | Lista passada ao `env_remove:` do `cmd.exec`; conversão de um resultado com `timed_out` no resultado `TIMEOUT` (-1). |
| `Config.env_value(variable)` | `common/config.mh` | Leitura de uma variável; a sensível e não vazia é relida com `sensitive: true`. |
| `Git.remote_options(repo, cwd)` | `common/git.mh` | Opções do `Shell` de um comando com remoto, que mantêm a credencial do repositório. |
| `Db.resolve(variable, test, read)`, `Db.agent_of(variable)` | `common/db.mh` | Regra pura do caminho do banco; agente de uma variável `<AGENT>_DB`. |
| `Db.open_test(agent)`, `Db.test_file(agent)` | `common/db.mh` | Passam a receber o agente: cada um tem o próprio banco de teste. |
| chaves `variable` e `test` da memória `ChosenDb` | `common/db.mh` | Substituem a chave `choice`. |
| `env_keep: not a credential of CommonVariables.credential_names: <names>`, `not a database variable: <name>` | `common/shell.mh`, `common/db.mh` | Mensagens de erro. |
| `TestSupport.run_mhl_with_env`; fixtures `tests/fixtures/shell-env.mh`, `git-credential.mh`, `config-read.mh`; `DbTestWorkflow` | `src/agents/tests/`, `common/tests/db.test.mh` | Apoio aos testes de processo com ambiente controlado. |

## Nomes acrescentados com o Drogon contínuo

Nomes criados em 2026-12-06, quando o Drogon passou a rodar de forma contínua, com um processo de execução por comando, e o disparo agendado passou a só enfileirar (decisão do usuário). Não têm forma em português. Os nomes do disparo agendado saíram no mesmo dia, com a decisão "Sem agendamento".

| Nome | Onde | O que é |
|---|---|---|
| `drogon/worker.mh`, entrada `command` | `src/agents/drogon/` | Processo de execução de um comando: materializa, confere o perfil, compila, roda as tentativas e grava o resultado. Não recebe credenciais. |
| `drogon/enqueue.mh`, entradas `automation` e `parameters` | `src/agents/drogon/` | **removido em 2026-12-06** (sem agendamento). Era o disparo agendado: gravava o comando `scheduled` com a `schedule_key` e terminava. |
| `drogon-scheduler` | serviço do Compose | **removido em 2026-12-06** (sem agendamento). Rodaria o `supercronic` com o crontab do Drogon. |
| `logs/worker/<command>.log` | `DRACARYS_DATA_DIR` | Saída de cada processo de execução. |

## Nomes acrescentados na Fase 03

Nomes criados em 2026-12-06 pelos dublês de teste, pelo monorepo de teste e pelo contrato da automação. Não têm forma em português.

### Contrato da automação e monorepo de teste

| Nome | Onde | O que é |
|---|---|---|
| marcadores `{parameters}` e `{result}` em `arguments`; `result: "file"` | `dracarys.json` | Lugar dos caminhos dos arquivos de parâmetros e de resultado na linha de comando; `file` é o único modo de resultado. |
| `os_version: "any"` | `profiles/<id>.json` | Perfil sem restrição de versão do SO. `sdk` é a versão mínima. |
| `runtime`: `Microsoft.NETCore.App 8.0`, `.NETFramework 4.8`; `build_tool`: `dotnet`, `msbuild` | `profiles/<id>.json` | Formato do runtime e ferramentas de build aceitas. |
| `linux-dotnet8-x64`, `linux-dotnet8-arm64`, `windows-dotnet8-x64`, `windows-dotnet-framework-48-x86`, `linux-dotnet10-x64` | `profiles/` | Perfis de teste. |
| `INVALID_PARAMETERS`, `INVALID_CONFIGURATION`, `UNEXPECTED_ERROR` (saída 1); `TARGET_TIMEOUT` (saída 4) | automações de referência | Códigos de falha das automações, além de `ELEMENT_NOT_FOUND` (saída 2) e `APPLICATION_UNAVAILABLE`. |
| `DRACARYS_TARGET_TIMEOUT_SECONDS` (padrão `100`) | automações de referência | Timeout da chamada HTTP à aplicação-alvo. `DRACARYS_TARGET_URL` já estava no glossário. |
| janela `Orders` | `extract-orders-winforms` | Título da janela lida por UI Automation (Fase 11). |
| `fixture.json` (`a` e `b` com `ref` e `sha`, `variant`); ref `refs/heads/fixture-b` | repositório bare do construtor | SHAs de A e B gravados pelo `build.mh`; B fica na branch `fixture-b`. |
| entradas `target`, `variant` (`standard`, `two-eligible`, `incompatible-dependency`) e `source` | `test-monorepo/build.mh` | Construtor do monorepo de teste. |
| `pipeline BuildTestMonorepo` (steps `Prepare`, `CommitA`, `CommitB`, `Record`), `tool MonorepoBuilder`; tipos `BuildPlan`, `FixtureCommit`, `MonorepoFixture`, `VariantFile` | `test-monorepo/build.mh` | Estrutura do construtor. |
| chave de config `dracarys.builder = test-monorepo`; diretório `build-work/` | repositório bare | Marca de um alvo criado pelo construtor; área temporária. |
| automações `legacy-invoices` e `legacy-shipments`; projeto `legacy-remoting`, classe `RemotingChannel` | variantes do construtor | Automações .NET Framework das variantes da Fase 09. |

### CLI de IA simulado

| Nome | Onde | O que é |
|---|---|---|
| entradas `dir` e `mode` (`cli-success`, `cli-failure`); saída `outcome` (`applied`, `already-applied`) | `fake-ai/fake-cli.mh` | CLI de IA simulado. `cli-failure` é a variante de falha. |
| `pipeline FakeCli` (step `Apply`), `tool FakeAiCli`, `tool FixturePatch`, `tool FixtureDocument`; prefixo `dracarys-fake-cli-` | `src/tests/fake-ai/` | Estrutura do CLI simulado e cópia MHL do diff da fixture. |

### FakeTargetApp

| Nome | Onde | O que é |
|---|---|---|
| `FAKE_TARGET_APP_HOLD_MS` | variável | Tempo de espera do modo `persistent-timeout`. |
| `normal` em `POST /_control/mode` | controle | Modo sem falha, ao lado de `unavailable`, `controlled-slow` e `persistent-timeout` da fixture. |
| `hold_ms` em `POST /_control/mode`; `waiting` em `GET /_control/barrier` | controle | Espera configurável; solicitações presas na barreira. |
| `GET /_control/state`: `layout`, `mode`, `hold_ms`, `received_first`, `waiting`, `requests` | controle | Inspeção do estado. |

### FakeGitHub

| Nome | Onde | O que é |
|---|---|---|
| `FAKE_GITHUB_REPOS_DIR`, `FAKE_GITHUB_HTML_URL` (padrão `https://github.example.test`), `FAKE_GITHUB_FIRST_PULL_NUMBER`, `FAKE_GITHUB_NEXT_ISSUE_NUMBER`, `FAKE_GITHUB_GIT` | variáveis | Repositórios bare servidos, URL das páginas, numeração e caminho do `git`. |
| `/_control/faults`: `target` (`git-upload-pack`, `git-receive-pack` ou `"METHOD path"`), `count`, `status`, `delay_ms`, `skip`, `remaining` | controle | Injeção de falhas. `skip` deixa passar os próximos comandos git (só as requisições autenticadas contam) antes de falhar; serve ao `pull-failure` (MO-04). |
| `/_control/tokens`: `token`, `login`, `scopes`; escopos `issues`, `pulls`, `contents:read`, `contents:write`, `releases` | controle | Tokens com escopo. |
| tokens `token-drogon`, `token-raven`, `token-gendry`, `token-samwell`; logins `drogon`, `raven`, `gendry`, `samwell` | padrão do dublê | Um token por agente. |
| `/_control/reset`: `first_pull_number`, `next_issue_number`; `/_control/state`: `repositories`, `full_name`, `comment_bodies`, `refs`, `tokens`, `faults` | controle | Reinício e inspeção. |
| usuário git `x-access-token` | git por HTTP | Usuário do Basic auth; a senha é o token. |
| `FAKES_TEST_GIT_TOKEN` | só nos testes | Token passado ao credential helper dos testes de git. |

### FakeAiProvider

| Nome | Onde | O que é |
|---|---|---|
| texto do modelo `{summary, patch}` | `/v1/messages`, `/v1/responses` | JSON devolvido como texto da resposta. |
| `GET /_control/mode`; `calls` (`messages`, `responses`, `total`) | controle | Modo atual e contagem de chamadas. |

## Nomes acrescentados na Fase 04

Nomes criados em 2026-12-06 pela sincronização do monorepo no Three-Eyed Raven. Não têm forma em português, salvo os que a seção "Mensagens" já traduz.

| Nome | Onde | O que é |
|---|---|---|
| `monorepo/` | `DRACARYS_DATA_DIR` | Cópia local do monorepo mantida pelo Raven: clone da branch `RAVEN_BRANCH`, com a versão disponível em `refs/dracarys/available`. O Drogon lê dela a partir da Fase 05. |
| `tool Sync`: `copy_state(dir)` (`missing`, `valid`, `corrupt`), `available_version(dir)`, `synchronize(cfg)`, `attempt(cfg, operation)`, `is_retryable(error, retry)`, `describe(outcome)` | `raven/lib/sync-tools.mh` | Estado da cópia, versão disponível, ciclo de sincronização com as tentativas, uma tentativa a partir de uma operação, regra de retentativa e linha de log do ciclo. |
| tipos `SyncConfig` (`dir`, `url`, `branch`, `max_attempts`, `retry_failures`, `credential`, `timeout_variable`, `timeout`), `SyncAttempt` (`ok`, `operation`, `commit_sha`, `error`, `operations`), `SyncOutcome` (`run`, `status`, `commit_sha`, `failed_operation`, `error`, `attempts`, `available`, `operations`) | `raven/lib/sync-tools.mh` | Entrada de `Sync.synchronize`, resultado de uma tentativa e resultado do ciclo. `credential` é o nome da variável do token, nunca o valor. |
| `tool SyncRuns`: `start`, `attempt`, `attempt_failed`, `succeed`, `record_failure`, `recover`, `interrupted`, `all` | `raven/lib/sync-tools.mh` | Gravação do ciclo em `sync_run`: início, cada tentativa, cada tentativa que falha, conclusão, falha, fechamento dos ciclos interrompidos na partida e o texto desse fechamento. |
| `tool SyncLoop`: `start`, `config`, `config_from`, `copy_dir`, `cycle`, `max_cycles`, `is_last`, `wait`; `prompt RavenSchemaSql` | `raven/lib/sync-tools.mh` | Apoio ao loop: validação e esquema na partida, configuração lida do ambiente, um ciclo, limite de ciclos e espera de `RAVEN_INTERVAL`. O `prompt` lê o `schema.sql` relativo ao arquivo. |
| `loop workflow RavenSync` (step `Cycle`, `mem cycles`) | `raven/sync.mh` | Daemon de sincronização do Raven (serviço `raven-sync`). |
| valores de `sync_run.failed_operation`: `clone`, `fetch`, `pull`, `unknown` | banco do Raven | Operação da falha. `unknown` quando a cópia não pôde ser inspecionada ou o processo terminou durante o ciclo. |
| `interrupted: the process ended before the run finished` | `sync_run.error` | Ciclo deixado `in_progress` por um processo encerrado, fechado como `failed` na partida seguinte. |
| `sync run <id>: …`, `sync iteration failed: …` | log do `raven-sync` | Linhas de log de cada ciclo, de cada tentativa que falha e da falha inesperada de uma iteração. |
| `Config.has_embedded_credentials(value)` | `common/config.mh` | Verdadeiro quando a URL tem usuário ou senha antes do host (`https://user:token@host/…`). |
| `tests/fixtures/sync-runs.mh` (`workflow SyncRunsDump`); linha `runs: <json>` | `src/agents/tests/` | Fixture que imprime as linhas de `sync_run` do banco em `RAVEN_DB`, para os testes de processo e o E2E. |
| `tests/sync-support.mh` (`tool SyncSupport`: `git`, `origin`, `commit`, `diverge`, `push`, `url`, `rev`, `environment`, `loop_file`, `run_loop`, `start`, `wait_for`, `contains`, `runs`, `is_root`) | `src/agents/tests/` | Apoio dos testes da sincronização: repositórios bare locais, ambiente de um processo `raven/sync.mh`, execução em primeiro plano ou em segundo plano e leitura de `sync_run`. |
| `tool SyncFixture` (`sync-tools.test.mh`), `tool SyncLoopCase` (`sync.test.mh`) | `src/agents/raven/` | Apoio local dos testes de unidade e de processo da sincronização. |
| `tool SyncE2e` | `src/tests/e2e/sync.test.mh` | Apoio dos cenários E2E: FakeGitHub (`/_control/reset`, `/_control/faults`), construção do repositório de cada cenário e um ciclo do Raven contra ele. |
| imagem `dracarys/fake-github:test` | `src/tests/e2e/compose.test.yml` | Imagem do FakeGitHub construída pelo Compose de teste. |
| `FAKE_GITHUB_PORT` (padrão `18080`) | `src/tests/e2e/compose.test.yml` e `sync.test.mh` | Porta do FakeGitHub publicada em `127.0.0.1`. |
| `E2E_GATEWAY_PORT` (padrão `18000`) | `src/tests/e2e/compose.test.yml`, `nginx.conf` e `execution.test.mh` | Porta do gateway `nginx` do E2E publicada em `127.0.0.1`; os testes chamam a API por ela. |
| `FAKE_TARGET_APP_PORT` (padrão `18081`) | `src/tests/e2e/compose.test.yml` e `execution.test.mh` | Porta da FakeTargetApp publicada em `127.0.0.1`, para os testes mudarem layout, modo e barreira pelo controle. |
| serviço `prepare-monorepo` | `src/tests/e2e/compose.test.yml` | Roda `src/tests/test-monorepo/build.mh` na imagem do Dracarys e cria o repositório bare `e2e/monorepo.git` servido pelo FakeGitHub, antes do `raven-sync`. |
| `src/tests/e2e/repos/` | host, fora do git | Diretório padrão de `FAKE_GITHUB_REPOS_DIR` no host, montado em `/srv/git` no contêiner. |
| projeto `dracarys-e2e`; repositórios `fixtures/sync-mo-01`, `sync-mo-02`, `sync-mo-04-fetch`, `sync-mo-04-pull`, `sync-mo-05`, `sync-mo-06` | compose e E2E | Nome do projeto do Compose de teste e repositórios bare de cada cenário MO. |

## Nomes acrescentados na Fase 05

Nomes criados em 2026-12-06 pela execução de automações no Drogon (F05-T01 a F05-T08) e pelo E2E da execução (F05-T11). Não têm forma em português.

### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `VERSION_UNAVAILABLE` | `command.result.failure.code` | A versão fixada não pôde ser materializada: a candidata não existe ou o `git archive`/`bsdtar` falhou. O comando termina `failed` sem iniciar a automação. |
| `INVALID_MANIFEST` | `command.result.failure.code` | O índice `dracarys.json`, o manifesto ou o perfil da versão fixada fere o contrato da automação; também a versão sem índice. |
| `INVALID_RESULT` | `command.result.failure.code`, `attempt.failure_code` | A tentativa terminou sem um arquivo de resultado válido para o código de saída (sem `summary`, sem `failure` com `code` e `message` numa saída diferente de 0, `data` que não é objeto) ou o programa não pôde ser iniciado. Não entra em `DROGON_RETRY_FAILURES` na fixture. |
| `AUTOMATION_UNKNOWN` (reuso) | `command.result.failure.code` | Também quando o índice da versão fixada não lista a automação ou quando a pasta que ele aponta não existe. |
| entrada `reserved_until` de `drogon/worker.mh` | `--input reserved_until=<YYYY-MM-DDTHH:MM:SSZ>` | Prazo da reserva gravado pelo loop. Cada gravação do processo de execução confere `id`, `status = 'running'` e este prazo. |
| `drogon/worker.input.json` (`schema WorkerInput`) | `src/agents/drogon/` | JSON Schema das entradas do processo de execução; o `.path` do schema localiza o `worker.mh` ao lado. |
| `state/worker/<command>` | `DRACARYS_DATA_DIR` | `--state-dir` de cada processo de execução, removido pelo loop depois que o comando termina. |
| `work/<command>/source`, `work/<command>/build`, `work/<command>/parameters.json`, `work/<command>/result.json` | `DRACARYS_DATA_DIR` | Versão materializada (o índice, a pasta da automação e os perfis listados), saída da compilação, arquivo de parâmetros e arquivo de resultado da tentativa corrente. |
| `DRACARYS_TEST_PLATFORM` (`linux`, `windows`, `darwin`) | variável de teste | Substitui `os.platform()` no processo de execução, para o caminho do Linux rodar no host de desenvolvimento com `dotnet` e `timeout` falsos no `PATH`. |

### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `tool Monorepo`: `copy_dir`, `available_ref`, `copy_state`, `available_version`, `repository` | `common/automations.mh` | Leitura da cópia do Raven, compartilhada pelo Raven e pelo Drogon (os métodos de mesmo nome de `Sync` e `SyncLoop` delegam a ela). |
| `tool AutomationContract`: `manifest_fields`, `profile_fields`, `is_automation_id`, `is_profile_id`, `parse`, `manifest_problems`, `profile_problems`, `field_problems`, `is_inner_path` | `common/automations.mh` | Regras do contrato da automação (`AUTOMATION-CONTRACT.md`) para o manifesto e o perfil. |
| `tool Catalog`: `read`, `is_catalog_file` (**removido em 2026-12-06**, com o índice do monorepo), `plan`, `profile_row`, `automation_row`, `store`, `load`, `commit`, `enabled_automations`, `profile`, `describe`; tipos `CatalogFile`, `CatalogPlan` | `common/automations.mh` | Catálogo do Drogon (F05-T01): leitura do commit, plano com a habilitação e os problemas, gravação em `profile`, `automation` e `catalog`. Os nomes do índice estão em "Nomes acrescentados com o índice do monorepo". |
| `tool Tar`: `program`, `program_for`, `extract_argv`, `create_argv`, `extract`, `create` | `common/tar.mh` | Único ponto do executável de tar: `bsdtar`, ou `tar` no Windows; só as flags `-x -f … -C …` e `-c -f …`. |
| `Git.materialize_paths`, `Git.entries`, `Git.files`, `Git.blob`, `Git.require_paths`, `Git.lines` | `common/git.mh` | Materialização de caminhos de um commit (`git archive -o <arquivo>.tar`, depois `Tar.extract`), entradas e arquivos de uma árvore, conteúdo de um blob e validação dos caminhos. |
| `tool Versions`: `pin`, `is_command_id`, `is_candidate_id`, `work_root`, `work_paths`, `candidate_file`, `automation_dir`, `materialize`, `archive_commit`, `extract_candidate`, `discard`; tipos `WorkPaths`, `Materialized` | `drogon/lib/versions.mh` | Fixação da versão e materialização em `work/<command>/source` (F05-T03). |
| `tool Durations` (`ms`, `seconds`), `tool Commands` (`deadline`, `reserve`, `running`, `recover`, `find`, `is_owned`, `owned`, `release`, `pin`, `start_attempt`, `end_attempt`, `finish`, `attempts`) | `drogon/lib/execution.mh` | Durações e tabela `command`: prazo, reserva atômica, recuperação de órfãos e gravações condicionadas à reserva (F05-T02, F05-T08). |
| `tool Compatibility` (`architecture`, `static_problem`, `runs_architecture`, `installed_problem`, `has_runtime`, `framework_release`, `has_sdk`, `compare_versions`, `version_parts`, `release_from_registry`, `hex`, `check`, `dotnet_list`, `registry_release`) | `drogon/lib/execution.mh` | Compatibilidade do perfil (F05-T04). |
| `tool Builds` (`project_name`, `is_framework`, `argv`, `program`, `build`), `tool Attempts` (`arguments`, `uses_gnu_timeout`, `argv`, `shell_timeout`, `run_attempt`, `classify`, `result_problem`, `invalid`, `is_retried`, `command_result`) | `drogon/lib/execution.mh` | Compilação (F05-T05) e tentativas (F05-T06). |
| `tool Execution` (`process`, `attempts`, `available`, `fail_before`, `summary_of`, `definition`, `discarded`, `describe`), `tool WorkerSettings` (`names`, `test_platform_variable`, `declaration`, `require_valid`, `config`, `config_from`, `interactive_desktop`) | `drogon/lib/execution.mh` | Execução de um comando do começo ao fim e configuração do processo de execução, sem credenciais. |
| tipos `WorkerConfig`, `AttemptResult`, `ExecutionOutcome` (`status`: `succeeded`, `failed`, `released`, `discarded`), `Definition`, `BuildOutcome` | `drogon/lib/execution.mh` | Configuração do processo, desfecho de uma tentativa, desfecho do processo, manifesto e perfil lidos, resultado da compilação. |
| `tool Triage` (`classify`, `pending`, `apply`) | `drogon/lib/triage.mh` | Triagem (F05-T07): grava `failure_class` uma vez. |
| `tool DrogonLoop` (`start`, `max_cycles_variable`, `max_cycles`, `is_last`, `settings`, `iterate`, `recover`, `recovery_text`, `available`, `reload`, `reserve`, `launch`, `launch_argv`, `worker_file`, `log_dir`, `log_file`, `state_root`, `state_dir`, `checked_id`, `classify`, `cleanup`, `names`, `base_name`, `is_done`, `discard_state`, `wait`); tipos `LoopSettings`, `IterationReport`; `prompt DrogonSchemaSql` | `drogon/drogon.mh` | Apoio do loop contínuo (F05-T08). |
| `loop workflow Drogon` (step `Iterate`, `mem cycles`, `mem catalog_commit`) | `drogon/drogon.mh` | Serviço `drogon`. |
| `workflow DrogonWorker` (steps `Validate`, `Execute`) | `drogon/worker.mh` | Processo de execução de um comando. |

### Mensagens e linhas de log

| Nome | Onde | O que é |
|---|---|---|
| `drogon started`, `drogon iteration failed: …` | log do `drogon` | Partida e falha inesperada de uma iteração. |
| `catalog loaded from <sha>: <n> automation(s), <m> profile(s); enabled: <ids>\|none`, `catalog: <problem>`, `catalog of <sha> not loaded: …` | log do `drogon` | Carga do catálogo e cada problema do plano (`<file>: …`, `profile <id> is not in the catalog`, `DROGON_ENABLED_AUTOMATIONS: <id> is not in the catalog`, `DROGON_ENABLED_PROFILES: <id> is not in the catalog`). |
| `command <id>: reserved until <deadline>; execution process started`, `command <id>: the execution process did not start: …` | log do `drogon` | Reserva e disparo. |
| `command <id>: orphaned (reserved until <deadline>); back to pending\|failed with INTERRUPTED after <n> attempt(s)` | log do `drogon` | Recuperação de um órfão. |
| `command <id>: <code> classified as <class>` | log do `drogon` | Triagem. |
| `attempt <n>: exit <code>; stdout: …; stderr: …`, `command <id>: attempt <n> failed with <code>; trying again` | `logs/worker/<command>.log` | Evidência de cada tentativa (trechos finais da saída) e retentativa. |
| `command <id>: succeeded after <n> attempt(s) on <version>`, `command <id>: failed with <code> after <n> attempt(s) on <version>: <message>`, `command <id>: no version available: back to pending`, `command <id>: reservation lost; <what> discarded` | `logs/worker/<command>.log` | Desfecho do processo de execução. |
| `The execution process ended before the command finished.`; `interrupted: the execution process ended before the reservation deadline, with no attempts left; reserved until <deadline>`; `interrupted: the execution process ended during the attempt` | `command.result`, `attempt.message` | Resumo e mensagens de `INTERRUPTED`. |
| `The attempt exceeded the timeout of <d>.`; `the attempt exceeded DROGON_ATTEMPT_TIMEOUT (<d>)` | `command.result` | Resumo e mensagem de `TIMEOUT`. |
| `The automation did not produce a valid result.`; `exit <n>: the result file is missing or is not JSON`, `… has no summary`, `… the data of the result file is not an object`, `… has no failure with code and message` | `command.result` | Resumo e mensagens de `INVALID_RESULT`. |
| `profile <id> is not enabled on this instance (DROGON_ENABLED_PROFILES)`, `operating system <os> required; this instance runs <os>`, `os_version <v> cannot be checked: only any is accepted while the minimum versions are open`, `architecture <a> required; this instance runs <a>`, `build tool msbuild requires windows`, `desktop session unavailable`, `runtime <runtime> not installed`, `SDK <sdk> or newer not installed`, `profile <id> is neither in the pinned version nor in the catalog` | `failure.message` de `PROFILE_INCOMPATIBLE` | Requisito ausente do perfil. |
| `build failed (exit <n>): <saída>`, `build failed: timeout of <d> exceeded`, `project <file> not found in the automation folder`, `build output <file> not found` | `failure.message` de `BUILD_FAILED` | Falha da compilação. |
| `automation <id> is not in version <sha>`, `automation <id> has no manifest in the pinned version`, `candidate <id> not found`, `version <v> could not be materialized: …` | `failure.message` | `AUTOMATION_UNKNOWN` e `VERSION_UNAVAILABLE`. |

### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `tests/drogon-support.mh` (`tool DrogonSupport`) | `src/agents/tests/` | Cópia do monorepo com `refs/dracarys/available`, comandos gravados como a API grava, `dotnet` e `timeout` falsos (`calls.log`, `timeout.log`, `runtimes.txt`, `sdks.txt`, `build.sh`, `run.sh`), barreira (`barrier`, `env.txt`), ambiente e execução de `drogon.mh` e `worker.mh`. |
| `tool ExecutionFixture`, `tool TriageFixture`, `tool LoopFixture`, `tool WorkerFixture` | `src/agents/drogon/tests/*.test.mh` | Apoio local dos testes de unidade e de processo. |
| `tests/fixtures/drogon-commands.mh` (`workflow DrogonCommandsDump`, step `Print`, entradas `ids`, `insert_id` e `insert_automation`; `tool DrogonDump`: `insert`, `ids`, `read`) | `src/agents/tests/fixtures/`, executado dentro do serviço `drogon` do E2E | Imprime uma linha `drogon: <json>` com o que a API não devolve: `catalog` (commit do catálogo), `enabled` (automações habilitadas), `running` (comandos em execução), `commands` (com `failure_class`) e `attempts` (linhas de `attempt`) dos ids pedidos. Com `insert_id`, grava antes um comando `manual` pendente para `insert_automation` (EX-05). Só para testes. |
| `tool ExecutionE2e` | `src/tests/e2e/execution.test.mh` | Apoio do E2E da execução (F05-T11): API pelo gateway (`request`, `submit`, `get`, `wait_status`, `wait_terminal`), leitura do banco do Drogon pela fixture acima (`db`, `insert_pending`, `wait_classified`, `wait_catalog`, `watch`, `sample`), política do serviço `drogon` (`policy`, `barrier_policy`, `ex_06_policy`, `configure`), controle da FakeTargetApp (`target_reset`, `target_mode`, `target_layout`, `barrier`, `wait_barrier`, `release`), issues do FakeGitHub (`issues`) e a `main` do repositório bare (`main_sha`, `move_main`, `push_incompatible_profile`). |
| perfil `linux-dotnet7-x64` e commit C | `profiles/linux-dotnet7-x64.json` no repositório bare do E2E, listado no índice `dracarys.json` | Dados do EX-06: o commit C, filho de B, criado pelo teste no host, acrescenta esse perfil (`Microsoft.NETCore.App 7.0`, ausente da imagem) ao índice e aponta a `extract-orders-audit` para ele. Não faz parte do monorepo de teste construído por `build.mh`. |
| `e2e-in-02-before-the-fix` | `Idempotency-Key` do E2E | Chave da execução do IN-02 que falha em A. Depois da correção, a mesma chave e o mesmo corpo devolvem essa execução, para conferir que ela não mudou. |

## Nomes acrescentados com o índice do monorepo

Nomes criados em 2026-12-06, quando a raiz do monorepo passou a ter o índice `dracarys.json` (decisão do usuário): só o que o índice lista entra no catálogo, e a automação pode ficar em qualquer pasta. Não têm forma em português. Os nomes `automations/<id>/dracarys.json` e `profiles/<id>.json` da seção "Contrato da automação e monorepo" continuam como a organização do monorepo de teste, não mais como regra.

### Contrato

| Nome | Onde | O que é |
|---|---|---|
| `dracarys.json` | raiz do monorepo | Índice do monorepo. Tem exatamente os campos `automations` e `profiles`. |
| `automations` | `dracarys.json` (raiz) | Objeto `<id da automação>` → caminho do manifesto. O caminho é relativo à raiz, com `/`, e termina em `/dracarys.json`; a pasta do manifesto é a pasta da automação. O id é igual ao `id` do manifesto. |
| `profiles` | `dracarys.json` (raiz) | Objeto `<id do perfil>` → caminho do arquivo do perfil, relativo à raiz, com `/`, terminado em `.json`. O id do perfil é a chave, não o nome do arquivo. |

### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `AutomationContract`: `index_file`, `index_fields`, `index_problems`, `index_problem`, `automation_entry_problems`, `profile_entry_problems`, `is_manifest_path`, `is_profile_path`, `manifest_folder`, `profile_paths`, `locate`; tipo `AutomationLocation` | `common/automations.mh` | Regras do índice e localização de uma automação numa versão: o caminho do manifesto, a pasta e os caminhos dos perfis, ou o código e a mensagem da falha. |
| `Catalog`: `listed_paths`, `text_of`, `refused`, `profile_entry`, `automation_entry`; tipo `CatalogSource` (`index`, `files`); campo `loadable` de `CatalogPlan` | `common/automations.mh` | Leitura do índice e dos arquivos que ele lista. Um plano com `loadable` falso (versão sem índice válido) não é gravado. `Catalog.is_catalog_file` saiu. |
| `Versions.automation_dir(paths, folder)`, campo `folder` de `Definition`, `Builds.build(cfg, definition, paths)` | `drogon/lib/versions.mh`, `drogon/lib/execution.mh` | A pasta da automação vem do índice da versão fixada. |
| `DrogonSupport.index(automations, profiles)` | `src/agents/tests/drogon-support.mh` | Texto de um índice com os caminhos do monorepo de teste (`automations/<id>/dracarys.json` e `profiles/<id>.json`). |
| `MonorepoBuilder`: `index_file`, `variant_automations`, `variant_index` | `src/tests/test-monorepo/build.mh` | As variantes `two-eligible` e `incompatible-dependency` exigem o índice da fonte e o reescrevem com `legacy-invoices` e `legacy-shipments`. |
| `src/tests/test-monorepo/dracarys.json` | monorepo de teste | Índice do monorepo de teste: as três automações de referência e os cinco perfis. |

### Mensagens

| Nome | Onde | O que é |
|---|---|---|
| `dracarys.json is not in version <v>`, `dracarys.json: <problema>` (`not a JSON object`, `missing field …`, `unknown field …`, `automations must be an object of automation ids and manifest paths`, `profiles must be an object of profile ids and profile paths`) | log do `drogon` (`catalog of <sha> not loaded: …`) e `failure.message` de `INVALID_MANIFEST` | Versão sem índice ou com índice inválido: não há catálogo dela, e o comando que a fixou termina sem iniciar a automação. |
| `dracarys.json: automation <id>: …`, `dracarys.json: profile <id>: …` (`the id must have lowercase letters, digits and hyphens`, `the id must have letters, digits, dots, underscores and hyphens`, `the path must be a dracarys.json file inside a folder of the monorepo, relative, with / as separator`, `the path must be a .json file inside the monorepo, relative, with / as separator`) | `catalog: <problema>` e `failure.message` de `INVALID_MANIFEST` | Entrada inválida do índice: só aquela automação ou aquele perfil fica fora. |
| `<caminho>: listed in dracarys.json but not in the commit` | `catalog: <problema>` | Arquivo listado que a versão não tem. |
| `id must be the automation id listed in dracarys.json` | problema do manifesto | Substitui `id must be the folder name, with lowercase letters, digits and hyphens`. |
| `source: dracarys.json not found in <dir>; the variant <v> lists its automations in it`, `source: dracarys.json is not JSON`, `source: dracarys.json must have the objects automations and profiles` | erro do `build.mh` | Variante sem índice válido na fonte. |

## Nomes acrescentados com a migração por pull request

Nomes criados em 2026-12-06, quando o Samwell passou a portar as automações legadas para o .NET moderno no Linux e a entregar a migração para validação humana em um pull request (decisão do usuário). Não têm forma em português. Saem a release, a tag, o `RegisterRelease`, o catálogo de versões migradas e o `DROGON_MIGRATED_VERSIONS`. As colunas do Samwell e do Raven que acompanham essa troca entram aqui na F09-T01, antes do código.

| Nome | Onde | O que é |
|---|---|---|
| `SAMWELL_TARGET_PROFILE` | variável do Samwell | Id do perfil Linux, listado no índice `dracarys.json`, que a automação migrada passa a usar. A candidata é compilada e testada nele. Substitui `SAMWELL_VALIDATION_PROFILES`. |
| `SAMWELL_BASE_BRANCH` | variável do Samwell | Branch base das migrações: origem da branch de migração e destino do pull request. |
| `migration/<automation>/<commit>` | branch de migração | `<commit>` são os 12 primeiros caracteres do commit de origem, o último commit da branch base que alterou a pasta da automação. Uma publicação retomada usa a mesma branch. |
| `OpenPullRequest` no servidor `raven-a2a-samwell`; `raven/a2a-samwell/OpenPullRequest.mh` | skill A2A | A mesma skill do Gendry, com `automation_id` na entrada. Responde `opened`, com número e URL, ou `revalidate`. Substitui `RegisterRelease`. |
| `DEPENDENCY_BLOCKED`, `CONSOLE_CONVERSION_BLOCKED`, `WINDOWS_ONLY_API`, `TESTS_FAILED`; `BUILD_FAILED`, o mesmo código da execução | códigos de bloqueio da migração | Dependência sem substituição compatível; Windows Forms sem conversão viável para Console; API exclusiva do Windows apontada pelo CA1416; testes do projeto falhando; candidata que não compila no perfil de destino. |
| `windows-only-api`, `legacy-versions`, `human-decision` | `doc/fixtures-de-teste.md` | Fixtures do MI-06, do MI-08 e do MI-09. |

## Nomes acrescentados na Fase 07

Nomes criados em 2026-12-06 pela abertura da issue de correção no Drogon e pelas notificações A2A entre os agentes e o Three-Eyed Raven (F07-T01 a F07-T09), e pela resposta de espera das skills do Raven (F07-T11). Não têm forma em português.

### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `DROGON_HTTP_TIMEOUT` | variável do Drogon | Duração de cada chamada HTTP do Drogon: à API REST do GitHub e ao servidor A2A do Raven. Obrigatória, sem padrão (decisão provisória da F07-T04). |
| título `<automation_id> fails with <failure_code>` | issue de correção | Título da issue aberta pelo Drogon. O corpo segue a issue #42 da fixture, com as seções `Failure data`, `How to reproduce`, `Observed result` e `Expected result` e a label `dracarys:fix`, que já estavam no glossário. |
| entrada de `RegisterIssue`: `notification_id`, `monorepo`, `issue_number`, `execution_id`; saída `{status: "registered"}` ou `{status: "retry", reason}` | skill A2A `RegisterIssue` | Contrato da skill do servidor `raven-a2a-drogon`. A mesma resposta `registered` volta para entregas repetidas; `retry` é a resposta de espera da linha seguinte. |
| resposta de espera `{status: "retry", reason}` | qualquer skill A2A do Three-Eyed Raven: `RegisterIssue` desde a F07-T11 e `OpenPullRequest` nas Fases 08 e 09 | A skill capturou uma falha passageira, como o banco do Raven ocupado (`SQLITE_BUSY`, `database is locked`), e devolve a tarefa completa com essa resposta em vez de falhar. `reason` explica a falha, sem dados da entrada. O remetente mantém a entrega `pending`, sem passar a `terminal`, e a reenvia com o mesmo `notification_id`, respeitando o backoff das entregas. Uma tarefa `failed` ou `rejected` continua sendo recusa definitiva. |
| `payload` de `delivery` com `operation = RegisterIssue`: `monorepo`, `issue_number`, `execution_id` | banco do Drogon | Entrada da skill sem o `notification_id`, que a entrega acrescenta a cada envio. |
| `delivery.error`: `refused: …`, `unauthorized: …`, `unknown task: …`, `transport: …`, `unexpected: …`, `unexpected answer of <operation>: …`, `retry: <reason>` | bancos dos remetentes | Motivo do último desfecho que não foi a resposta terminal. `unauthorized:` (HTTP 401) segura a entrega até a próxima partida do remetente. `retry:` registra a resposta de espera da skill; a entrega fica `pending` e é reenviada depois do backoff. |
| serviço `raven-a2a-drogon` | `src/tests/e2e/compose.test.yml` | `mhl serve a2a --addr :8710 /opt/dracarys/agents/raven/a2a-drogon`, com o token em `MHL_SERVE_TOKEN`. Já citado em `VARIABLES.md`; o nome passa a existir no compose. |
| `RAVEN_A2A_DROGON_PORT` (padrão `18710`) | `src/tests/e2e/compose.test.yml` e `issues.test.mh` | Porta do `raven-a2a-drogon` publicada em `127.0.0.1` no E2E, para os testes chamarem a skill com o token certo e com o errado. |
| `E2E_WRONG_TOKEN` | variável de teste, só no `docker compose exec` da fixture `github-issues.mh` | Token recusado pelo FakeGitHub, para provar que a falha 401 cita o código sem o token. |

### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `tool GitHub`: `create_issue`, `list_issues`, `get_issue`, `add_labels`, `remove_label`, `comment`, `comments`, `call`, `request`, `exchange`, `send`, `headers`, `token`, `check`, `error_message`, `error_detail`, `url`, `path`, `is_repository`, `list_query`, `per_page`, `max_pages`, `number_segment`, `label_segment`, `is_pull_request`, `issue_of`, `label_names`, `comment_of`; tipos `GitHubRepository` (`api_url`, `repository`, `credential`, `timeout_variable`, `timeout`), `GitHubIssue` (`number`, `html_url`, `title`, `body`, `state`, `labels`), `GitHubComment` (`id`, `body`, `user`), `GitHubResponse` (`status`, `body`, `json`, `error`) | `common/github.mh` | Cliente REST do GitHub, parte de issues (F07-T01). `credential` é o nome da variável do token, nunca o valor. |
| `tool A2a`: `send`, `get_task`, `send_envelope`, `get_envelope`, `post`, `exchange`, `token`, `interpret`, `error_outcome`, `task_outcome`, `completed`, `first_text`, `parse`, `outcome`; tipos `A2aTarget` (`url`, `credential`, `timeout_variable`, `timeout`), `A2aResponse` (`status`, `body`, `error`), `A2aOutcome` (`kind`, `task`, `response`, `reason`); enum `A2aOutcomeKind` (`Completed`, `InProgress`, `Unauthorized`, `Refused`, `UnknownTask`, `Transport`, `Unexpected`) | `common/a2a.mh` | Cliente A2A JSON-RPC sobre `http.post` (F07-T04). |
| `tool Deliveries`: `operations` (`RegisterIssue`, `OpenPullRequest`), `terminal_statuses`, `waiting_statuses` (`retry` em todas as operações, F07-T11), `waiting_reason`, `record`, `find`, `open`, `due`, `is_due`, `is_held`, `backoff_seconds`, `process`, `process_one`, `apply`, `change`, `answered`, `save`, `release_unauthorized`, `describe`; tipos `DeliveryChange` (`status`, `a2a_task`, `attempts`, `response`, `error`), `DeliveryStep` (`notification_id`, `operation`, `from`, `to`, `kind`, `reason`, `response`, `error`, `resent`) | `common/deliveries.mh` | Entregas pendentes do remetente (F07-T05). `resent` marca o reenvio com o mesmo `notification_id` depois de um `-32001`. Uma resposta de `waiting_statuses` devolve a entrega a `pending` (F07-T11). |
| `tool IssueTemplate` (`label`, `failure_code`, `title`, `failure_data`, `field_names`, `body`, `yaml`, `scalar`, `reproduce`, `observed`, `expected`, `code`, `block`, `parse`, `add_pair`, `unquote`, `is_for`), `tool DrogonIssues` (`github`, `raven`, `monorepo`, `pending`, `find_command`, `last_success`, `find`, `open_issue`, `record`, `attempt_output`, `unnotified`, `payload`, `notify`); tipos `OpenedIssue`, `IssueNotice` | `drogon/lib/issues.mh` | Modelo da issue e abertura sem duplicidade (F07-T02, F07-T03) e registro da entrega `RegisterIssue`. |
| `tool RavenNotifications` (`open`, `monorepo`, `issue_problems`, `is_uuid`, `check_issue`, `answer_register_issue`, `retry_or_fail`, `is_transient`, `transient_markers`, `retry`, `register_issue`, `receive`, `same_payload`, `find`, `link`, `links`); tipos `RegisterIssueInput`, `RegisterIssueOutput` (`status`, `reason`) | `raven/lib/notifications.mh` | Registro idempotente das notificações no banco do Raven (F07-T06) e resposta `retry` na falha passageira do banco (F07-T11). |
| `export workflow RegisterIssue` (step `Register`, var `answer`) | `raven/a2a-drogon/RegisterIssue.mh` | Skill A2A do servidor `raven-a2a-drogon`. A saída é a resposta inteira (`output: answer`), para que `registered` não leve o campo `reason`. |
| `DrogonLoop`: `open_issues`, `issue_of`, `notify`, `deliver`, `log_delivery`; campos `github`, `raven` e `monorepo` de `LoopSettings`; campos `issues`, `notified` e `delivered` de `IterationReport` | `drogon/drogon.mh` | Passo 6 do Drogon no loop principal (F07-T08). |

### Mensagens e linhas de log

| Nome | Onde | O que é |
|---|---|---|
| `drogon started; deliveries held by HTTP 401 released: <n>` | log do `drogon` | Substitui `drogon started` (Fase 05): a partida devolve à fila as entregas seguradas por um 401. |
| `command <id>: issue #<n> opened: <url>`, `command <id>: issue #<n> found open: <url>`, `command <id>: the issue could not be opened: …` | log do `drogon` | Abertura da issue, ou a issue já aberta encontrada depois de um reinício. |
| `command <id>: RegisterIssue for issue #<n> recorded as delivery <notification_id>` | log do `drogon` | Entrega registrada. |
| `delivery <notification_id> (<operation>): <de> -> <para>: …` | log do `drogon` | Cada transição de uma entrega. |
| `RegisterIssue refused: …` (`monorepo <m> is not DRACARYS_MONOREPO`, `notification_id must be a UUID`, `execution_id must be a UUID`, `issue_number must be an integer greater than or equal to 1`), `notification <id> was already received with other data` | tarefa `failed` do `raven-a2a-drogon` | Recusa definitiva da skill. |
| `transient database failure: <mensagem do SQLite>` | `reason` da resposta `retry` das skills do Raven | Falha passageira capturada (F07-T11), por exemplo `Sqlite.execScript: sql-sqlite: database is locked`. |
| `delivery <notification_id> (<operation>): sent -> pending: retry: <reason>`, `the skill asked to send again later` | log do `drogon` (aviso) e `common/deliveries.mh` | Resposta de espera de uma entrega (F07-T11); o segundo texto substitui um `reason` vazio. |
| `GitHub GET\|POST\|… /repos/<owner>/<repo><path>: HTTP <status>: <message> (<field> <code> …)`, `GitHub <method> <path>: <transport error>`, `<VAR>: missing`, `GitHub: the repository must be owner/repo`, `GitHub: the API URL is empty`, `GitHub: the state of an issue list must be open, closed or all`, `GitHub: an issue number must be a positive integer`, `GitHub: label <label> cannot go in a path`, `GitHub: the response is not an issue`, `GitHub: unsupported method <m>` | falhas de `common/github.mh` | Nenhuma traz o token. |
| `A2A: invalid skill name`, `A2A: the notification id is empty`, `A2A: the task id is empty`, `A2A: the target has no credential variable`, `HTTP 401: the server refused the token`, `JSON-RPC <code>: <message>`, `task <state>: <message>`, `task in state <state>`, `the response is not a JSON-RPC object`, `the response has neither result nor error`, `the result of the completed task is not a JSON object` | falhas e motivos de `common/a2a.mh` | Motivo (`reason`) de cada desfecho. |
| `unknown delivery operation: <op>`, `the payload of a delivery must be an object`, `<reason>; resent with the same notification_id: <reason>` | `common/deliveries.mh` | Recusas de `record` e o motivo do reenvio. |

### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `tests/raven-support.mh` (`tool RavenServer`: `url`, `card`, `environment`, `start`, `stop`, `restart`, `log`) | `src/agents/tests/` | Sobe `mhl serve a2a` sobre `raven/a2a-drogon` numa porta fixa de loopback, com `RAVEN_DB` no arquivo de teste do Raven e o token em `MHL_SERVE_TOKEN` no ambiente do processo; para pelo PID e reinicia (o servidor perde as tarefas). |
| `extension data RavenLockDb`, `tool RavenLock` (`hold`, `release`) | `src/agents/tests/raven-support.mh` | F07-T11: outra conexão ao banco de teste do Raven, que segura uma transação de escrita (`BEGIN IMMEDIATE`) até `release`, como outro escritor faria. |
| `tests/fixtures/raven-lock.mh` (`workflow RavenDbLock`, step `Hold`, entradas `marker` e `max_seconds`; `tool RavenDbLockFiles`: `held`, `release`, `discard`, `wait_release`) | `src/agents/tests/fixtures/`, dentro do serviço `raven-a2a-drogon`, em segundo plano | F07-CA07 no E2E: segura uma transação de escrita no banco do Raven, grava `<marker>.held` e só faz rollback quando `<marker>.release` existe (ou depois de `max_seconds`). Só para testes. |
| `GitHubFixture`, `A2aFixture`, `DeliveryFixture`, `IssueFixture`, `NoticeFixture`, `NotifyFixture` | `common/tests/github.test.mh`, `a2a.test.mh`, `deliveries.test.mh`, `drogon/tests/issues.test.mh`, `raven/tests/notifications.test.mh`, `drogon/tests/notifications.test.mh` | Apoio de cada arquivo de teste da fase. |
| `tests/fixtures/drogon-issue.mh` (`workflow DrogonIssueWithoutRecord`, step `Open`, entrada `command`) | `src/agents/tests/fixtures/`, num contêiner avulso do serviço `drogon` | F07-CA02: abre a issue de um comando como o loop faria (`DrogonLoop.issue_of`) e para antes de gravá-la. Imprime `issue: <json>`. Só para testes. |
| `tests/fixtures/raven-notifications.mh` (`workflow RavenNotificationsDump`, step `Print`) | `src/agents/tests/fixtures/`, dentro do serviço `raven-a2a-drogon` | Imprime `raven: <json>` com `notifications` e `links` do banco do Raven. Só para testes. |
| `tests/fixtures/github-issues.mh` (`workflow GitHubIssuesProbe`, step `Exercise`, entrada `label`; `tool GitHubProbe`: `repo`, `missing_issue`, `wrong_token`) | `src/agents/tests/fixtures/`, dentro do serviço `drogon` | Exercita o cliente do GitHub contra o FakeGitHub e imprime `github: <json>`. Só para testes. |
| `deliveries` e `issue_number` no dump de `drogon-commands.mh` | `src/agents/tests/fixtures/drogon-commands.mh` | As entregas cujo `payload.execution_id` é um dos ids pedidos e o número da issue de cada comando. |
| `tool IssuesE2e` (`raven_url`, `raven_token`, `raven`, `links_of`, `wait_link`, `wait_delivered`, `delivered`, `issues_of`, `label_names`, `faults`, `add_fault`, `clear_faults`, `wait_fault_used`, `remaining`, `github_probe`, `issue_without_record`, `db_offline`, `drogon_log`, `send`, `settle`, `fixable_failure`, e da F07-T11 `lock_marker`, `in_raven`, `is_locked`, `lock_raven`, `release_raven`, `wait_recorded`, `wait_log_line`, `log_line`); `ExecutionE2e.wait_issue_url`; `export tool ExecutionE2e` | `src/tests/e2e/issues.test.mh`, `src/tests/e2e/execution.test.mh` | Apoio do E2E das issues e notificações (F07-T09). |
