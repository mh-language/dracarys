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
| `GENDRY_RESERVA_EXPIRACAO` (Fase 08; aprovada em 2026-12-07) | `GENDRY_RESERVATION_TTL` |
| `GENDRY_IA_REPETIR_HTTP` (Fase 08) | `GENDRY_AI_RETRY_HTTP` |
| `GENDRY_GITHUB_TOKEN`, `GENDRY_API_URL`, `GENDRY_RAVEN_URL`, `GENDRY_RAVEN_TOKEN` | mesmos nomes |
| `SAMWELL_BANCO` | `SAMWELL_DB` |
| `SAMWELL_HABILITADO` | `SAMWELL_ENABLED` |
| `SAMWELL_HORARIO` | `SAMWELL_DAILY_TIME` |
| `SAMWELL_FUSO` | `SAMWELL_TIME_ZONE` |
| `SAMWELL_AUTOMACOES_ELEGIVEIS` | `SAMWELL_ELIGIBLE_AUTOMATIONS` |
| `SAMWELL_DOTNET_DESTINO` | `SAMWELL_TARGET_DOTNET` |
| `SAMWELL_PERFIS_VALIDACAO` | `SAMWELL_VALIDATION_PROFILES`: **removido em 2026-12-06** (migração por pull request; saiu do código em 2026-12-07, na F09-T01); no lugar, `SAMWELL_TARGET_PROFILE` |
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
| Samwell: `ciclo`, `dependencia_avaliada`, `tentativa_ciclo`, `validacao_migracao`, `publicacao`, `entrega` | `cycle`, `assessed_dependency`, `cycle_attempt`, `migration_validation`, `publication`, `delivery` (`migration_validation` e `publication` foram revistas na F09-T01, com a migração por pull request) |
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
| `delivery.operation`: `RegistrarIssue`, `AbrirPullRequest`, `RegistrarRelease`; índice `entrega_status` | `RegisterIssue`, `OpenPullRequest`; `delivery_status`; `RegisterRelease`: **removido em 2026-12-07** do `CHECK` dos três esquemas (F09-T01, migração por pull request) |
| Raven, `sync_run`: `iniciada_em`, `terminada_em`, `status`, `branch`, `commit_sha`, `operacao_falha`, `erro`, `tentativas` | `started_at`, `ended_at`, `status`, `branch`, `commit_sha`, `failed_operation`, `error`, `attempts` |
| Raven, `sync_run.status`: `em_andamento`, `concluida`, `falhou`; índice `sincronizacao_status` | `in_progress`, `succeeded`, `failed`; `sync_run_status` |
| Raven, `notification`: `id_notificacao`, `remetente`, `operacao`, `payload`, `status`, `resposta`, `recebida_em`, `atualizada_em` | `notification_id`, `sender`, `operation`, `payload`, `status`, `response`, `received_at`, `updated_at` |
| Raven, `notification.status`: `recebida`, `registrada`, `aberto`, `revalidar`, `pendente`, `consumida` | `received`, `registered`, `opened`, `revalidate`; `pending` e `consumed`, as respostas do `RegisterRelease`: **removido em 2026-12-07** (F09-T01, migração por pull request) |
| Raven, `notification.sender`: `drogon`, `gendry`, `samwell`; restrições `notificacao_remetente`, `notificacao_status`; índice `notificacao_operacao` | mesmos valores; `notification_sender`, `notification_status`; `notification_operation`. Desde a F09-T01, `samwell` chega com `OpenPullRequest` |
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
| Samwell, `cycle.status`: `em_andamento`, `encerrado`; `cycle.outcome`: `publicada`, `bloqueada`, `falhou`, `sem_candidata` | `in_progress`, `closed`; `blocked`, `failed`, `no_candidate`; `published`: **removido em 2026-12-07** (F09-T01, migração por pull request); no lugar, `proposed` |
| Samwell, `cycle.decision_kind`: `console`, `winforms`; índices `ciclo_data`, `ciclo_automacao` | mesmos valores; `cycle_date`, `cycle_automation` |
| Samwell, `assessed_dependency`: `ciclo_id`, `tipo`, `nome`, `versao`, `compatibilidade`, `substituicao`, `detalhe`, `avaliada_em` | `cycle_id`, `kind`, `name`, `version`, `compatibility`, `replacement`, `detail`, `assessed_at` |
| Samwell, `assessed_dependency.kind`: `projeto`, `pacote`, `referencia`, `nativa`, `com`, `api_windows`, `arquitetura`, `desktop` | `project`, `package`, `reference`, `native`, `com`, `windows_api`, `architecture`, `desktop` |
| Samwell, `assessed_dependency.compatibility`: `compativel`, `substituivel`, `bloqueio` | `compatible`, `replaceable`, `blocking` |
| Samwell, `cycle_attempt`: `ciclo_id`, `numero`, `instancia`, `etapa`, `iniciada_em`, `terminada_em`, `desfecho`, `codigo_falha`, `mensagem` | `cycle_id`, `number`, `instance`, `stage`, `started_at`, `ended_at`, `outcome`, `failure_code`, `message` |
| Samwell, `cycle_attempt.stage`: `selecao`, `avaliacao`, `migracao`, `validacao`, `publicacao`, `notificacao` | `selection`, `assessment`, `migration`, `validation`, `publication`, `notification` |
| Samwell, `cycle_attempt.outcome`: `concluida`, `falhou`, `interrompida` | `succeeded`, `failed`, `interrupted` |
| Samwell, `migration_validation`: `id`, `ciclo_id`, `perfil_id`, `iniciada_em`, `terminada_em`, `resultado`, `codigo`, `resultado_origem`, `resultado_candidata`, `detalhes` | `id`, `cycle_id`, `profile_id`, `started_at`, `ended_at`, `result`, `code`, `details`; `source_result` e `candidate_result`: **removido em 2026-12-07** (F09-T01, migração por pull request: a origem não é executada). As colunas novas estão em "Nomes acrescentados com a migração por pull request" |
| Samwell, `migration_validation.result`: `aprovada`, `divergente`, `indisponivel`, `falhou`; índice `validacao_migracao_ciclo` | `failed`; `migration_validation_cycle`; `approved`, `divergent` e `unavailable`: **removido em 2026-12-07** (F09-T01, migração por pull request); no lugar, `passed` e `skipped` |
| Samwell, `publication`: `ciclo_id`, `automacao_id`, `versao`, `commit_origem`, `commit_destino`, `destino`, `branch`, `tag`, `manifesto`, `release_id`, `release_url`, `id_notificacao`, `confirmacao`, `publicada_em`, `confirmada_em` | `cycle_id`, `automation_id`, `source_commit`, `target_framework`, `branch`, `notification_id`, `published_at`; `version`, `target_commit`, `tag`, `manifest`, `release_id`, `release_url`, `confirmation` e `confirmed_at`: **removido em 2026-12-07** (F09-T01, migração por pull request: sem tag nem release). As colunas novas estão em "Nomes acrescentados com a migração por pull request" |
| Samwell, `publication.confirmation`: `pendente`, `consumida`; índices `publicacao_tag`, `publicacao_automacao` | `publication_automation`; `publication.confirmation` (`pending`, `consumed`) e `publication_tag`: **removido em 2026-12-07** (F09-T01, migração por pull request) |
| Samwell, branch e tag de migração `migracao/<automacao>/<versao>` | `migration/<automation>/<version>`: **removido em 2026-12-06** (migração por pull request); no lugar, a branch `migration/<automation>/<commit>`, sem tag. As tabelas `migration_validation` e `publication` foram revistas na F09-T01 (2026-12-07). |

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

## Nomes acrescentados com a proteção do git

Nomes criados em 2026-12-07, depois do incidente dos testes de git (um `git config` rodado numa cópia com `.git` quebrado subiu até o repositório do projeto). Ficam aqui, junto dos nomes do `Shell` e do `Git` que completam. Não têm forma em português.

| Nome | Onde | O que é |
|---|---|---|
| `ShellOptions.env` | `src/agents/common/shell.mh` | Variáveis definidas no ambiente do processo filho (`{NOME: "valor"}`), pela opção `env:` do `cmd.exec`, depois da remoção das credenciais. Nunca leva credencial. |
| `Shell.child_variables(variables)` | `src/agents/common/shell.mh` | Confere o `env`: nome de variável, valor texto e nenhum nome da lista de credenciais. |
| `Git.ceiling(dir)` | `src/agents/common/git.mh` | O pai absoluto do diretório, que `Git.shell_options` e `Git.remote_options` passam em `GIT_CEILING_DIRECTORIES` (variável do próprio git) a todo comando rodado num diretório: o git procura o repositório só no próprio diretório, nunca acima dele. |
| `Monorepo.repository_state(result)`, `Monorepo.is_own_repository(stdout)` | `src/agents/common/automations.mh` | Regra do `copy_state` sobre o `git rev-parse --show-prefix --show-toplevel --absolute-git-dir` da cópia: `valid` só quando a cópia é o topo da própria árvore e o diretório git é o seu `.git`; o git que não roda falha. |
| `env: not a variable name with a text value: <names>`, `env: a credential reaches a child only through env_keep: <names>` | `src/agents/common/shell.mh` | Mensagens de erro. |
| `GitFixture.nested`, `snapshot`, `attempt`, `every_operation`, `unexpected`, `is_outside_a_repository`; `CopyCase` | `src/agents/common/tests/git.test.mh`, `common/tests/automations.test.mh` | Apoio aos testes de regressão: um repositório EXTERNO do teste, com uma cópia quebrada dentro, e a foto do que um comando poderia mudar nele. |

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
| `/_control/tokens`: `token`, `login`, `scopes`; escopos `issues`, `pulls`, `pulls:read`, `contents:read`, `contents:write` | controle | Tokens com escopo. O escopo `releases` saiu na F09-T01; `pulls:read` entrou nela. |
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

Nomes criados em 2026-12-06, quando o Samwell passou a portar as automações legadas para o .NET moderno no Linux e a entregar a migração para validação humana em um pull request (decisão do usuário). Não têm forma em português. Saem a release, a tag, o `RegisterRelease`, o catálogo de versões migradas e o `DROGON_MIGRATED_VERSIONS`. As colunas do Samwell e do Raven que acompanham essa troca entraram na F09-T01, na subseção "Variáveis, esquemas e entregas (F09-T01)".

| Nome | Onde | O que é |
|---|---|---|
| `SAMWELL_TARGET_PROFILE` | variável do Samwell | Id do perfil Linux, listado no índice `dracarys.json`, que a automação migrada passa a usar. A candidata é compilada e testada nele. Substitui `SAMWELL_VALIDATION_PROFILES`. |
| `SAMWELL_BASE_BRANCH` | variável do Samwell | Branch base das migrações: origem da branch de migração e destino do pull request. |
| `migration/<automation>/<commit>` | branch de migração | `<commit>` são os 12 primeiros caracteres do commit de origem, o último commit da branch base que alterou a pasta da automação. Uma publicação retomada usa a mesma branch. |
| `OpenPullRequest` no servidor `raven-a2a-samwell`; `raven/a2a-samwell/OpenPullRequest.mh` | skill A2A | A mesma skill do Gendry, com `automation_id` na entrada. Responde `opened`, com número e URL, ou `revalidate`. Substitui `RegisterRelease`. |
| `DEPENDENCY_BLOCKED`, `CONSOLE_CONVERSION_BLOCKED`, `WINDOWS_ONLY_API`, `TESTS_FAILED`; `BUILD_FAILED`, o mesmo código da execução | códigos de bloqueio da migração | Dependência sem substituição compatível; Windows Forms sem conversão viável para Console; API exclusiva do Windows apontada pelo CA1416; testes do projeto falhando; candidata que não compila no perfil de destino. |
| `windows-only-api`, `legacy-versions`, `human-decision` | `doc/fixtures-de-teste.md` | Fixtures do MI-06, do MI-08 e do MI-09. |

### FakeGitHub (F09-T01)

| Nome | Onde | O que é |
|---|---|---|
| `POST /_control/repos/{owner}/{repo}/pulls/{number}/merge` | controle | Merge de um PR aberto, sem árvore de trabalho: a base não muda se já contém o head, avança por fast-forward se é ancestral dele e, nos outros casos, ganha um commit de merge (`git merge-tree --write-tree` e `git commit-tree`). A base só avança se não mudou desde a leitura. Respostas: 200 com o PR; 404 para PR desconhecido; 409 `{message, conflicts}` para conflito ou base que mudou, sem alterar refs nem objetos; 422 para PR que não está aberto, branch ausente ou repositório sem bare. Usado no MI-02. |
| `POST /_control/repos/{owner}/{repo}/pulls/{number}/close` | controle | Fecha um PR sem merge. Repetir devolve 200 sem mudar o `closed_at`; um PR com merge dá 422. Usado no MI-09. |
| `merged`, `merged_at`, `merge_commit_sha`, `closed_at` | campos do PR no dublê | Como no GitHub, no GET, na listagem e no `/_control/state`. `merge_commit_sha` é o commit para onde a base aponta depois do merge. Um PR com merge não pode ser reaberto (422). |
| commit de merge do dublê | git | Autor e committer `FakeGitHub <noreply@github.example.test>`; mensagem `Merge pull request #<n> from <owner>/<head>`, uma linha em branco e o título. |
| `pulls:read` | escopo de token | Só lê PRs, na listagem e no GET. O `token-samwell` passa a `[contents:write, pulls:read]`: o Samwell lê os PRs de migração e nunca os cria. |

### Variáveis, esquemas e entregas (F09-T01)

Nomes criados em 2026-12-07, no alinhamento do código existente à migração por pull request. Os nomes que saíram estão marcados nas tabelas de origem: `SAMWELL_VALIDATION_PROFILES` em "Variáveis de ambiente"; `RegisterRelease` do `delivery.operation`, `pending` e `consumed` do `notification.status`, a tabela `release` do Raven, `published` do `cycle.outcome` e as colunas antigas de `migration_validation` e `publication` em "Nomes completados na tradução do código".

| Nome | Onde | O que é |
|---|---|---|
| `SAMWELL_TARGET_PROFILE: expected format: profile id of the index dracarys.json (letters, digits, dots, hyphens or underscores, starting with a letter or digit)` | problema da partida do Samwell | Formato do id de perfil, o mesmo de `AutomationContract.is_profile_id`. A presença do perfil no índice da ponta de `SAMWELL_BASE_BRANCH`, com `os: linux`, é conferida pelo ciclo (F09-T02). |
| `SAMWELL_ENABLED: Samwell runs only on Linux, since the checks of a migration run on the Linux target profile (this instance runs <platform>)` | problema da partida do Samwell | Com `SAMWELL_ENABLED=true` fora do Linux (`os.platform()`), a validação recusa a partida. Com `false`, o Samwell valida em qualquer sistema e não roda o ciclo. |
| `SamwellConfig.problems_on(raw, platform)`, `SamwellConfig.platform_problems(raw, platform)`, `SamwellConfig.require_valid()` | `samwell/validate.mh` | Regra pura dos problemas da partida numa plataforma (os de cada variável e depois o da plataforma), o problema da plataforma sozinho e a leitura do ambiente com `os.platform()`, que falha uma vez com todos. |
| `SamwellConfig.is_enabled(raw)`, `SamwellConfig.ai_problems(raw)` | `samwell/validate.mh` | Regras puras: `SAMWELL_ENABLED` é `true`; e os problemas da combinação das variáveis de IA e da credencial do fornecedor, que só contam com o Samwell habilitado. Um Samwell desabilitado não recebe credencial de IA (credenciais mínimas, decisão do usuário de 2026-12-08); o formato de cada `SAMWELL_AI_*` continua conferido. |
| `SAMWELL_GITHUB_TOKEN` (nome mantido) | variável do Samwell | Passa a publicar as branches de migração e a ler os PRs; nunca cria PRs. Antes publicava commits, tags e releases. |
| `pull_request.automation_id`; restrição `pull_request_subject`; índice `pull_request_automation` | banco do Raven | O PR de correção do Gendry tem `issue_number` e não tem `automation_id`; o PR de migração do Samwell tem `automation_id` e não tem issue. A restrição exige exatamente um dos dois. `issue_number` passa a aceitar `NULL`. |
| `PullRequestRequest.automation_id` | `raven/lib/pull-requests.mh` | A automação de um pedido de PR de migração, gravada em `pull_request.automation_id`. O pedido do Gendry não a tem. |
| `migration_validation`: `commit_sha`, `kind`, `output` | banco do Samwell | Uma linha por verificação de um commit da candidata: `commit_sha` é o commit verificado; `kind` é `build` (compilação com o CA1416 como erro), `tests` (os projetos de teste da solução) ou `ca1416` (o analisador sem API exclusiva do Windows); `output` é o trecho relevante da saída. Mantêm-se `id`, `cycle_id`, `profile_id` (o `SAMWELL_TARGET_PROFILE` da verificação), `started_at`, `ended_at`, `result`, `code` e `details`. |
| `migration_validation.result`: `passed`, `failed`, `skipped`; `migration_validation.code`: `BUILD_FAILED`, `TESTS_FAILED`, `WINDOWS_ONLY_API` | banco do Samwell | Os mesmos valores do `PullRequestCheckStatus` do `OpenPullRequest`. `failed` exige um dos três códigos de bloqueio, e só `failed` tem código. `skipped` é a verificação que não se aplica, como os testes de uma solução sem projeto de teste. |
| `publication`: `target_branch`, `verified_commit`, `pr_number`, `pr_url`, `created_at`, `requested_at`, `opened_at`, `updated_at`; restrição `publication_branch` | banco do Samwell | A branch `migration/<automation>/<commit>` (a restrição confere `<commit>` com os 12 primeiros caracteres de `source_commit`), a branch base de destino do PR (`SAMWELL_BASE_BRANCH`), o commit verificado (vai como `validated_commit` no `OpenPullRequest`), a entrega (`notification_id` e `requested_at`) e o PR (`pr_number`, `pr_url` e `opened_at`). `published_at` passa a ser o push da branch ou a conferência da branch existente. |
| `cycle.outcome`: `proposed` | banco do Samwell | Ciclo encerrado com o PR de migração aberto (F09-T08). Substitui `published`. |

### Ciclo diário (F09-T02)

Nomes criados em 2026-12-07 pelo ciclo diário do Samwell: o horário, a reserva `refs/dracarys/migration/<YYYY-MM-DD>` e a retomada. O conteúdo da reserva, `{instance, automation_id, source_commit, target_framework, reserved_at}`, já estava em "Nomes previstos nos specs das próximas fases" e passa a ser usado aqui. Não têm forma em português.

#### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `samwell/samwell.mh`: `loop workflow Samwell` (step `Iterate`, `mem cycles`) | entrada do serviço `samwell` | O loop do Samwell, sem `max` e sem `--resume`: valida a configuração na partida (com `DRACARYS_MAX_CYCLES` e a plataforma), aplica o esquema e, a cada iteração, faz uma passada do ciclo diário. |
| `samwell/base`, `samwell/control` | `DRACARYS_DATA_DIR` | A cópia da instância de `SAMWELL_BASE_BRANCH`, de onde sai o índice conferido antes da reserva (e, nas próximas tarefas, a seleção), e o repositório bare só com `origin`, por onde passam as operações na ref do dia. |
| `cycle_attempt.stage`: `selection` | banco do Samwell | Etapa da tentativa aberta na reserva, ou na retomada, até a avaliação (F09-T04). A retomada abre a tentativa seguinte na etapa da última. |
| `cycle_attempt.outcome`: `interrupted`, com `message` `the process ended during the attempt` | banco do Samwell | A partida do loop fecha assim as tentativas que ficaram abertas: o processo que as tinha terminou. |
| `cycle.outcome`: `failed`, com `justification` `reservation lost: <reason>` e `evidence` `{ref, sha, content}` | banco do Samwell | Ciclo aberto nesta instância cuja ref do dia sumiu, passou a outra instância ou aponta outra automação, outro commit ou outro destino. A tentativa aberta, se houver, fecha `failed` com o mesmo motivo. |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `tool SamwellLoop`: `start`, `prepare`, `iterate`, `max_cycles_variable`, `max_cycles`, `is_last`, `wait`, `failed`, `failed_line`, `reset`; `prompt SamwellSchemaSql` | `samwell/lib/cycle.mh` | O corpo do loop: a validação e o preparo do banco na partida (esquema, WAL e as tentativas interrompidas), uma passada por iteração, o limite de iterações dos testes e a espera de 2 s quando a passada não mudou nada. |
| `tool CycleConfig`: `read`; tipo `CycleSettings` (`instance`, `data_dir`, `monorepo`, `monorepo_url`, `credential`, `enabled`, `daily_time`, `time_zone`, `eligible`, `base_branch`, `target_dotnet`, `target_profile` e, desde a F09-T03, `github`) | `samwell/lib/cycle.mh` | As variáveis do Samwell lidas no ponto de uso, sem nenhuma credencial: `credential` é o nome da variável do token. |
| `tool CyclePaths`: `root`, `base`, `control` | `samwell/lib/cycle.mh` | Os caminhos sob `DRACARYS_DATA_DIR/samwell`. |
| `tool CycleRules`: `ref`, `minutes`, `due_date`, `decode`, `reservation`, `choose`, `standing`, `same_reservation`, `lost_reason`, `target_runtime`, `profile_path`, `profile_problem` e as linhas de log (`reserved_line`, `resumed_line`, `skipped_line`, `no_candidate_line`, `unreserved_line`, `lost_line`, `blocked_day_line`, `failed_line`, `started_line`) | `samwell/lib/cycle.mh` | As regras puras do ciclo: a ref da data, a data devida pelo horário e fuso, o conteúdo da reserva, a escolha da primeira candidata, a situação do dia, o motivo de uma reserva perdida, o perfil de destino (F09-CA10) e o texto de cada linha. |
| `tool CycleRecords`: `find`, `open_cycles`, `open`, `close_without_candidate`, `lose`, `start_attempt`, `last_stage`, `interrupt_open`, `interrupted_message`, `cycles`, `attempts` | `samwell/lib/cycle.mh` | O que o ciclo grava no SQLite do Samwell: o ciclo da data, aberto a partir da reserva ou encerrado `no_candidate` e `failed`, e as tentativas. |
| `tool MigrationCycle`: `pass`, `pass_with`, `continue_open`, `open_with`, `reserve`, `after_conflict`, `resume`, `adopt`, `skip`, `unreserved`, `candidates`, `check_profile`, `proceed`, `control`, `base`; o estado do processo: `note_blocked_day`, `checked`, `mark_checked`, `hold`, `is_held`, `reset`; `result`, `busy` | `samwell/lib/cycle.mh` | A passada do ciclo: primeiro o ciclo aberto da instância (conferido uma vez por processo), depois o da data devida. `candidates` é o ponto da seleção (F09-T03, `samwell/lib/selection.mh`, com `selection_settings`); `proceed`, o ponto das etapas seguintes (F09-T04 em diante). `pass_with` e `open_with` recebem as candidatas no lugar da seleção, para os testes. O estado do processo (`memory CycleMemory`, kv em memória) guarda os ciclos já conferidos, as datas retidas, a data pulada, o último problema do perfil e a data já avisada; `busy` diz se a passada mudou algo, e então o loop não espera. |
| tipos `MigrationCandidate` (`automation_id`, `source_commit`), `MigrationReservation`, `ProfileTarget` (`profile`, `dotnet`, `branch`, `commit`), `ProfileCheck` (`commit`, `problem`), `CycleResult` (`outcome`, `date`, `cycle`, `busy`); enums `DayStanding` (`Closed`, `Resume`, `Adopt`, `Lost`, `Skip`, `Free`) e `CycleOutcome` (`Idle`, `Reserved`, `Resumed`, `Waiting`, `Skipped`, `NoCandidate`, `Unreserved`, `Lost`, `Failed`) | `samwell/lib/cycle.mh` | A candidata da seleção, já na ordem, o conteúdo da ref do dia, o alvo e o resultado da conferência do perfil, o resultado de uma passada e as situações e os desfechos. |
| `tool MonorepoCopy`: `control`, `refresh`, `is_repository`, `empty`, `index`, `read_json` | `common/automations.mh` | A cópia de um agente e o seu repositório bare de controle, generalizados do `FixCopy` do Gendry, que passa a delegar a eles sem mudar o comportamento. |
| `SamwellConfig.require_valid_with(extra)` | `samwell/validate.mh` | A validação da partida com variáveis a mais do loop (`DRACARYS_MAX_CYCLES`): todos os problemas das variáveis e depois o da plataforma, numa falha só. `require_valid()` passa a chamá-la sem variáveis a mais. |

#### Mensagens e linhas de log

| Nome | Onde | O que é |
|---|---|---|
| `samwell started (instance <id>, daily cycle at <HH:MM> <time zone>, target <netX.Y> on profile <id>); attempts interrupted: <n>` | log do `samwell` (info) | Partida com `SAMWELL_ENABLED=true`. |
| `samwell started (instance <id>) with SAMWELL_ENABLED=false: the daily cycle does not run; attempts interrupted: <n>` | log do `samwell` (info) | Partida desabilitada: o loop só espera. |
| `migration cycle <date>: reserved refs/dracarys/migration/<date> for automation <a> at commit <sha> (target <netX.Y>)` | log do `samwell` (info) | Esta instância criou a ref do dia por compare-and-swap. |
| `migration cycle <date>: resumed automation <a> at commit <sha> (attempt <n>)` | log do `samwell` (info) | Reinício ou retentativa: a mesma automação e o mesmo commit da ref. |
| `migration cycle <date>: refs/dracarys/migration/<date> belongs to instance <x> (automation <a>); this instance skips the day`; `… does not hold a migration reservation; this instance skips the day` | log do `samwell` (info, warn) | Outra instância tem o dia, ou a ref não tem uma reserva de migração legível. |
| `migration cycle <date>: no eligible candidate; the cycle ends without a reservation` | log do `samwell` (info) | O ciclo termina `no_candidate`, sem ref. |
| `migration cycle <date>: not reserved: SAMWELL_TARGET_PROFILE: profile <id> …` | log do `samwell` (error) | F09-CA10. O problema é um destes: `cannot be checked on <branch> (commit <sha>): <problema do índice>`; `is not in the index dracarys.json of <branch> (commit <sha>)`; `of <branch> (commit <sha>) is invalid: <problemas>`; `of <branch> (commit <sha>) has os <os>, not linux`; `of <branch> (commit <sha>) has runtime <runtime>, not Microsoft.NETCore.App <X.Y> of SAMWELL_TARGET_DOTNET (<netX.Y>)`. |
| `migration cycle <date>: reservation lost (<reason>); the cycle ends failed` | log do `samwell` (error) | `<reason>`: `refs/dracarys/migration/<date> is gone`, `… belongs to instance <x>`, `… names automation <a> at commit <sha> (target <netX.Y>)` ou `… does not hold a migration reservation`. |
| `migration cycle <date>: not opened: the cycle of <date> is still in progress on this instance` | log do `samwell` (info) | Uma vez por data e por processo, enquanto um ciclo anterior desta instância está aberto. |
| `migration cycle <date>: <reservation\|resumption> failed: <message>; next try in 60 s` | log do `samwell` (error) | Falha de git ou de banco na passada; a data, ou o ciclo aberto, espera 60 s. |
| `samwell iteration failed: <message>` | log do `samwell` (error) | Falha inesperada fora da passada. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `tests/fixtures/samwell-cycle.mh` (`workflow SamwellCycleRun`, entradas `passes` e `candidates`; linhas `pass: <outcome> <date>`, `cycles: <json>`, `attempts: <json>`) | `src/agents/tests/` | O corpo do loop sem o loop e sem a conferência da plataforma, para os testes de processo em qualquer sistema: valida as variáveis, prepara o banco como a partida, faz as passadas com as candidatas dadas e imprime o banco. |
| `tests/samwell-support.mh` (`tool SamwellWorld`) | `src/agents/tests/` | Origem bare local com o índice e os perfis, as refs do dia lidas e escritas por fora do módulo, as configurações e as execuções da fixture e do `samwell.mh`. |

### Seleção (F09-T03)

Nomes criados em 2026-12-08 pela seleção das automações legadas do Samwell. Não têm forma em português.

#### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `refs/dracarys/migration-blocks/<automation>/<commit>`, com `<commit>` nos 12 primeiros caracteres do commit de origem | ref do monorepo | A mesma forma de `<commit>` da branch `migration/<automation>/<commit>`. A seleção só confere se a ref existe no remoto; quem a cria, com a justificativa, é o histórico de um ciclo bloqueado (F09-T10). |
| commit de origem: `git --literal-pathspecs log -1 --first-parent --format=%H <ponta> -- <pasta>` | seleção do Samwell | O último commit da linha de primeiros pais de `SAMWELL_BASE_BRANCH` que alterou a pasta da automação. Um merge que trouxe mudança para a pasta é ele mesmo o commit de origem. |
| automação legada | seleção do Samwell | O projeto do manifesto declara `TargetFrameworkVersion` `v1.0` a `v4.8.1` ou TFM `net11` a `net481` (.NET Framework), `netcoreappX.Y` (.NET Core) ou `netX.Y` anterior a `SAMWELL_TARGET_DOTNET`. Com vários frameworks (`TargetFrameworks`, ou os elementos repetidos sob condições), vale o mais antigo, e qualquer .NET Framework é mais antigo que qualquer .NET Core ou .NET moderno. Um sufixo de plataforma (`-windows`) não muda a versão; um valor com `$(…)` não é lido. |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `tool SelectionRules`: `short_commit`, `branch_prefix`, `migration_branch`, `block_ref`, `without_comments`, `elements`, `is_space`, `monikers`, `framework`, `version_of`, `number`, `compare`, `is_older`, `oldest`, `target`, `is_legacy`, `skipped`, `location_verdict`, `manifest_problem`, `project_verdict`, `source_verdict`, `is_own_head`, `exclusion`, `order`, `report`, `is_warning`, `skipped_line`, `candidates_line` | `samwell/lib/selection.mh` | As regras puras da seleção: os nomes da branch e da ref de bloqueio, os frameworks declarados no projeto e o mais antigo, a regra de legada, o veredito de cada automação, as exclusões por PR e por bloqueio, a ordem e as linhas de log. |
| `tool MigrationSelection`: `at_commit`, `verdict`, `file`, `facts`, `facts_of`, `note` | `samwell/lib/selection.mh` | As leituras: o índice, o manifesto e o projeto na cópia base, o commit de origem, os PRs no GitHub e a ref de bloqueio pelo repositório de controle; `note` escreve as linhas com a data do ciclo. |
| tipos `SelectionSettings` (`eligible`, `base_branch`, `target_dotnet`, `github`), `DotnetFramework` (`moniker`, `net_framework`, `version`), `LegacyAutomation` (`automation_id`, `folder`, `project`, `source_commit`, `framework`), `SkippedAutomation` (`automation_id`, `skip`, `reason`), `SourceVerdict` (`automation_id`, `candidate`, `skipped`), `MigrationFacts` (`automation_id`, `pulls`, `blocked`), `SelectionReport` (`commit`, `candidates`, `skipped`); enum `SelectionSkip` (`Unlisted`, `Invalid`, `Unrecognized`, `Current`, `OpenPullRequest`, `ClosedPullRequest`, `Blocked`) | `samwell/lib/selection.mh` | A configuração da seleção (sem credencial: `github.credential` é o nome da variável), um framework de projeto, uma candidata, uma automação deixada de fora e o motivo, o resultado da leitura de uma automação, o que o GitHub e o remoto dizem de uma candidata e o relatório da seleção. |
| `GitHub.list_pulls(repo, state, branch)`, `GitHub.pulls_query`, `GitHub.merged_of`; campo `GitHubPull.merged` | `common/github.mh` | A listagem paginada dos PRs por `state` (`open`, `closed`, `all`) e, com uma branch, pelo filtro `head=<owner>:<branch>`; `merged` vem de `merged` ou de `merged_at`, porque a listagem do GitHub só traz o segundo. |
| `Git.last_change(repo, sha, path)` | `common/git.mh` | O commit de origem: o último commit por primeiros pais que alterou o caminho, lido literalmente, ou `""` sem nenhum. |
| `CycleSettings.github`; `MigrationCycle.candidates(settings, date, commit)`, `MigrationCycle.selection_settings` | `samwell/lib/cycle.mh` | O repositório do GitHub do Samwell (`GITHUB_API_URL`, `DRACARYS_MONOREPO`, o nome `SAMWELL_GITHUB_TOKEN` e 60 s por chamada) e o ponto da seleção no ciclo, que escreve as linhas com a data e passa as candidatas, na ordem, ao `CycleRules.choose`. |

#### Mensagens e linhas de log

| Nome | Onde | O que é |
|---|---|---|
| `migration cycle <date>: automation <a> is not a candidate: <reason>` | log do `samwell` (warn para `Unlisted`, `Invalid` e `Unrecognized`; info para os demais) | Uma linha por automação de `SAMWELL_ELIGIBLE_AUTOMATIONS` deixada de fora. `<reason>`: `it is not in the index dracarys.json of <branch> (commit <sha>)`; o problema do índice ou da entrada (`dracarys.json: automation <a>: …`); `<manifesto>: listed in dracarys.json but not in the commit`; `<manifesto>: <problemas>`; `<projeto>: the project of the manifest is not in the commit`; `<projeto>: no target framework that the selection recognizes (TargetFrameworkVersion, TargetFramework or TargetFrameworks)`; `<projeto> targets <moniker>, not older than SAMWELL_TARGET_DOTNET (<netX.Y>)`; `pull request #<n> of <branch> is open`; `pull request #<n> of <branch> was closed without merge at the source commit`; `refs/dracarys/migration-blocks/<a>/<commit> blocks the source commit`; `no commit up to <sha> changed <pasta>`. |
| `migration cycle <date>: candidates in order: <a> (<moniker> at <commit>), …` | log do `samwell` (info) | As candidatas na ordem da seleção, com o framework mais antigo e os 12 primeiros caracteres do commit de origem; só quando há alguma. |
| `SAMWELL_TARGET_DOTNET: <valor> is not a modern .NET netX.Y (net5.0 or later)` | falha da seleção | O destino aceito pela partida (`net[1-9][0-9]*.[0-9]+`) que não é um .NET moderno, como `net4.8`. A passada falha e retém a data por 60 s. |
| `GitHub: the state of a pull request list must be open, closed or all` | falha de `common/github.mh` | Recusa antes de qualquer chamada. |
| `selection: a 40-character commit is expected`, `selection: version digits expected`, `selection: no facts for automation <a>` | falhas de `samwell/lib/selection.mh` | Erros de programação, fora do fluxo normal. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `tests/fixtures/samwell-selection.mh` (`workflow SamwellSelectionRun`, step `Run`, entrada `date`; linha `selection: <json>`) | `src/agents/tests/` | A seleção num processo com o ambiente do Samwell (o token do GitHub só nele): atualiza a cópia base, roda a seleção na ponta, escreve as linhas com a data e imprime o relatório. |
| entrada `candidates` = `null` de `tests/fixtures/samwell-cycle.mh` | `src/agents/tests/fixtures/` | A passada usa a seleção de verdade em vez das candidatas dadas. |
| `SamwellWorld`: `seed`, `origin_of`, `put_automation`, `commit_file`, `commit_all`, `push_branch`, `old_project`, `sdk_project`, `run_selection`; `tool SamwellGitHub` (`port`, `url`, `dll`, `unavailable`, `probe`, `start`, `stop`, `grant`, `open_pull`, `close_pull`, `merge_pull`, `control`, `fault`, `environment`) | `src/agents/tests/samwell-support.mh` | Automações com projetos de cada framework na origem bare, commits e branches de teste, e o FakeGitHub do build local na porta 18799, sobre a mesma pasta de repositórios, com o token de teste do Samwell só de leitura de PRs. |
| `SelectionTest` | `samwell/tests/selection.test.mh` | Apoio do arquivo de teste da seleção. |

### Avaliação (F09-T04)

Nomes criados em 2026-12-08 pela avaliação dos projetos e das dependências do Samwell. Não têm forma em português. As escolhas marcadas "para confirmar" estão em "Bloqueios e decisões" do `specs/progresso.md`, na "Decisão de implementação (F09-T04)".

#### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `assessed_dependency.project` | banco do Samwell | Projeto da solução que usa a dependência: caminho no monorepo, com `/`. Numa linha `project`, o projeto que faz a referência; para um projeto que vem da solução (o do manifesto, os da pasta da automação ou os de um `.sln`/`.slnx`), ele mesmo ou o arquivo da solução. A chave passa a `(cycle_id, project, kind, name)`. |
| `assessed_dependency.classified_by`: `catalog`, `ai` | banco do Samwell | Quem classificou: as regras e o catálogo determinísticos, ou a IA, para um caso fora do catálogo. |
| `assessed_dependency.kind`: `path` | banco do Samwell | Caminho no estilo do Windows no código-fonte. Os nomes (`name`) são `drive-letter paths`, `UNC paths` e `backslash separators`. |
| `name` das linhas `architecture` e `desktop` | banco do Samwell | `PlatformTarget` e `RuntimeIdentifier` (a versão traz os valores declarados); `OutputType` (`WinExe`), `UseWindowsForms`, `UseWPF`, `TargetFramework` (com `-windows`) e `manifest kind` (`winforms`, só no projeto do manifesto). |
| `name` das linhas `windows_api` e `com` do código-fonte | banco do Samwell | As famílias: `System.Windows.Forms`, `System.Drawing`, `System.Web`, `System.ServiceModel` (WCF), `.NET Remoting`, `AppDomain`, `Registry`, `WMI`, `EventLog`, `UI Automation` e `COM activation`; um P/Invoke tem o nome da biblioteca, sem extensão (`user32`, `kernel32`, `libc`), em `windows_api` para as DLLs do Windows e em `native` para as demais. |
| `assessed_dependency.detail` | banco do Samwell | Obrigatório numa linha `blocking`. O motivo, seguido das evidências: até três linhas `<arquivo>:<linha>: <texto>` do código, o `HintPath` de uma referência ou o item do projeto. |
| `cycle.block_code` | banco do Samwell | Código do bloqueio do ciclo: `DEPENDENCY_BLOCKED` (avaliação), `CONSOLE_CONVERSION_BLOCKED` (porte), `BUILD_FAILED`, `TESTS_FAILED` ou `WINDOWS_ONLY_API` (verificação). Todo ciclo `blocked` tem um, e só ele. |
| `cycle.justification` de `DEPENDENCY_BLOCKED` | banco do Samwell | `DEPENDENCY_BLOCKED: <kind> <name>[ <version>] used by <project>[ (via <projeto> -> <projeto>)]: <detail>`, um trecho por dependência `blocking`, separados por `; `. O `via` é a cadeia de `ProjectReference` que leva ao projeto que usa a dependência, a partir do projeto da solução e sem ele próprio; vazio quando quem a usa é o projeto da solução. |
| `cycle.evidence` de `DEPENDENCY_BLOCKED` | banco do Samwell | `{code, block_ref, dependencies: [{project, kind, name, version, detail, classified_by, via}]}`. |
| `cycle.justification` `assessment failed: <code>: <message>` e `cycle.evidence` `{code, stage, attempts}` | banco do Samwell | Ciclo encerrado `failed` pela avaliação: uma falha final, ou a terceira falha repetível da etapa. |
| conteúdo de `refs/dracarys/migration-blocks/<automation>/<commit>`: `{instance, automation_id, source_commit, target_framework, local_date, code, justification, blocked_at}` | ref do monorepo | Criada pelo ciclo bloqueado na avaliação, antes de fechar o ciclo; a justificativa vai cortada em 2000 bytes. Uma ref que já existe vale como criada. A seleção deixa a automação de fora enquanto o commit de origem for o mesmo (MI-04). |
| `cycle_attempt.stage`: `assessment`, `migration` | banco do Samwell | A tentativa passa de `selection` a `assessment` quando a avaliação começa e a `migration` quando ela termina sem bloqueio: o ciclo espera o porte (F09-T05). Uma retomada em `assessment` refaz a avaliação do início e substitui as linhas; em `migration`, não a refaz. |
| `cycle_attempt.failure_code`: `DEPENDENCY_BLOCKED`, `ASSESSMENT_FAILED`, `AUTOMATION_INVALID`, `AI_INVALID_CLASSIFICATION` e os códigos do módulo de IA (`AI_*`) | banco do Samwell | A tentativa do bloqueio fecha `failed` com `DEPENDENCY_BLOCKED`. `ASSESSMENT_FAILED`: falha operacional (git, banco), repetível. `AUTOMATION_INVALID`: a automação da reserva fora do índice da ponta, ou o manifesto ou o projeto do manifesto inválidos ou ausentes no commit de origem; final. `AI_INVALID_CLASSIFICATION`: a resposta da IA fora do formato; final. |
| `SAMWELL_AI_RETRY_HTTP`, `SAMWELL_AI_API_URL`, `SAMWELL_AI_TEST_COMMAND`, `SAMWELL_AI_TIMEOUT`; `SAMWELL_AI_PROVIDER` `test` | variáveis do Samwell | As mesmas variáveis de IA do Gendry (`AiConfig.variables("SAMWELL")`), com a credencial do fornecedor exigida na partida, e o tempo máximo de cada chamada (padrão `30m`). |
| `DRACARYS_DATA_DIR/samwell/migration/<date>/assessment` (`work`, `ai-<n>`) | pasta do Samwell | Área da avaliação do ciclo: `work` é o diretório de trabalho do CLI de IA, esvaziado antes de cada chamada, e `ai-<n>`, a saída da chamada `n`. A avaliação lê o código dos objetos do git da cópia base, sem materializar. |
| bloco `<dracarys-dependencies automation="<a>" commit="<12>">` | prompt da avaliação | Os casos fora do catálogo, um objeto JSON por linha: `{id, kind, name, version, project, evidence}`, com `id` `d<n>`. No máximo 50 por chamada e 40000 bytes de linhas. |
| `{"dependencies": [{"id", "compatibility", "replacement", "detail"}]}` | resposta da IA na avaliação | Cada `id` do bloco exatamente uma vez; `compatibility` é `compatible`, `replaceable` (com `replacement`) ou `blocking` (com `detail`). Lida do texto, de um bloco `json` ou do primeiro `{` ao último `}`. Fora disso, `AI_INVALID_CLASSIFICATION`. |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `type AiAnswerText` (`result`, `text`); `Ai.ask`, `AiCli.ask`, `AiApi.ask`, `AiApi.unanswered` | `common/ai.mh` | Uma chamada cujo resultado é o próprio texto da resposta, sem patch: os mesmos modos, credenciais e classes de falha do `propose`, que passa a usar o `ask` sem mudar de comportamento. |
| tipos `AssessmentSettings` (`monorepo_url`, `base_branch`, `target_dotnet`, `target_profile`, `ai`, `work_dir`), `AssessmentTarget` (`cycle_id`, `automation_id`, `source_commit`), `AssessmentContext` (`target_dotnet`, `target_profile`, `architecture`, `entry`, `manifest_kind`), `XmlToken`, `ProjectItem`, `ProjectFacts`, `SolutionProject`, `ProjectLink`, `SolutionMap`, `SourceMatch`, `SourceHit`, `DependencyVerdict`, `AssessedDependency`, `AiVerdicts`, `AssessmentResult` (`ok`, `retry`, `code`, `message`, `projects`, `dependencies`) | `samwell/lib/assessment.mh` | A configuração da avaliação (sem credencial), a automação e o commit do ciclo, os fatos de um projeto, a solução (projetos e ligações), uma linha do código, uma dependência avaliada e o resultado. |
| `tool ProjectXml`, `tool SolutionRules`, `tool DependencyRules`, `tool AssessmentCatalog`, `tool SourceRules`, `tool AssessmentAi`, `tool AssessmentRules`, `tool AssessmentRecords`, `tool MigrationAssessment` (`perform`, que nunca lança); `prompt AssessmentAiInstructions`, `prompt AssessmentAiTask` | `samwell/lib/assessment.mh` | A leitura leve do XML dos projetos; a solução e as referências entre projetos; as dependências de cada projeto; o catálogo determinístico; o código-fonte; a IA dos casos fora do catálogo; as regras do resultado e da justificativa; a gravação em `assessed_dependency`; e a avaliação, que lê a cópia base. |
| `CycleSettings.ai`; `CyclePaths.migration`, `CyclePaths.assessment`; `CycleOutcome` `Assessed`, `Blocked`, `Abandoned` | `samwell/lib/cycle.mh` | As configurações de IA do ciclo (`AiConfig.settings("SAMWELL", …, "SAMWELL_AI_TIMEOUT")`), a área do ciclo e da avaliação, e os desfechos da passada: avaliado sem bloqueio, bloqueado e encerrado `failed`. |
| `CycleRecords`: `open_attempt`, `set_stage`, `close_attempt`, `failed_attempts`, `block`, `close_failed`; `CycleRules`: `max_failures`, `block_content`, `failed_justification`, `abandons`, `assessed_line`, `counted`, `blocked_line`, `assessment_failed_line`, `abandoned_line`; `MigrationCycle`: `assess`, `block`, `assessment_failed`, `assessment_settings`, `target_of` | `samwell/lib/cycle.mh` | As etapas no ciclo: a tentativa aberta e a sua etapa, o bloqueio (a ref e o ciclo `blocked`), a falha da etapa (60 s de espera e, na terceira, o ciclo `failed`) e as linhas de log. `proceed` passa a receber `now`. |

#### Mensagens e linhas de log

| Nome | Onde | O que é |
|---|---|---|
| `migration cycle <date>: assessed automation <a> at commit <12>: <n> dependencies in <p> projects (<c> compatible, <r> replaceable; <k> classified by the AI)` | log do `samwell` (info) | Avaliação sem bloqueio; o ciclo segue para o porte. Com 1, o substantivo fica no singular (`1 dependency`, `1 project`; `CycleRules.counted`). |
| `migration cycle <date>: the cycle ends blocked with DEPENDENCY_BLOCKED (<ref>): <justificativa>` | log do `samwell` (warn) | Avaliação com dependência `blocking`. |
| `migration cycle <date>: assessment failed (attempt <n>, failure <k> of 3): <code>: <message>; next try in 60 s` | log do `samwell` (error) | Falha repetível: a próxima tentativa abre depois de 60 s. |
| `migration cycle <date>: assessment failed; the cycle ends failed: <code>: <message>` | log do `samwell` (error) | Falha final, ou a terceira falha repetível da etapa. |
| `the AI classification is invalid: <problemas>` | mensagem de `AI_INVALID_CLASSIFICATION` | Os problemas, sem repetir texto da resposta: `the answer has no JSON object with a dependencies array`, `item <n> is not an object with a string id`, `item <n> has an unknown id`, `<id> appears more than once`, `<id>: compatibility must be compatible, replaceable or blocking`, `<id>: a replaceable dependency needs a replacement`, `<id>: a blocking dependency needs a detail`, `missing: <ids>`. |
| `<entry>: the project of the manifest is not in the source commit <sha>`; `assessment: the source commit <sha> is not in the base copy of <branch>` | mensagens da avaliação | A primeira é `AUTOMATION_INVALID`; a segunda, `ASSESSMENT_FAILED`. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `SamwellWorld`: `ai_settings`, `no_ai`, `fake_ai`, `fake_ai_script`, `ai_folder`, `ai_set`, `ai_unset`, `ai_calls`, `ai_record`, `ai_prompt`, `invoices_project`; `SAMWELL_AI_PROVIDER=test` e `SAMWELL_AI_TEST_COMMAND` no ambiente dos processos | `src/agents/tests/samwell-support.mh` | O CLI de IA simulado da avaliação: um script `sh` numa pasta do teste que grava o prompt, a pasta de trabalho e os nomes das variáveis que recebeu, e responde com o arquivo `answer`, ou classifica todos os `id` do prompt com o `verdict` dado, ou sai com o código de `exit` (`ai_set` e `ai_unset` escrevem e apagam esses arquivos; `ai_record` lê o que a chamada `n` gravou: `prompt`, `cwd` ou `env`). Sem ele, o comando padrão (`no_ai`, `sh -c "exit 3"`) falha se a IA for chamada. `invoices_project` comita o projeto do manifesto de `legacy-invoices`. |
| `AssessmentTest` | `samwell/tests/assessment.test.mh` | Apoio do arquivo de teste da avaliação. |
| entrada `operation` (`fix`, `ask`) e linha `ai-answer: <json>` de `tests/fixtures/ai-propose.mh`; `AiProcess.ask` | `src/agents/tests/fixtures/`, `common/tests/ai.test.mh` | O `Ai.ask` num processo com as credenciais falsas, contra o `FakeAiProvider` ou uma porta fechada. |

### Porte (F09-T05)

Nomes criados em 2026-12-08 pelo porte por IA do Samwell, com Windows Forms convertido em Console. Não têm forma em português. As escolhas marcadas "para confirmar" estão em "Bloqueios e decisões" do `specs/progresso.md`, na "Decisão de implementação (F09-T05)".

#### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `migration_port` (`cycle_id`, `attempt`, `base_commit`, `candidate_commit`, `summary`, `files`, `changes`, `interactions`, `ported_at`) | banco do Samwell | O porte que passou nas conferências: a tentativa, o commit da ponta de `SAMWELL_BASE_BRANCH` de onde ele partiu, o commit local da candidata, o resumo da IA, os caminhos alterados (`files`), as mudanças que a IA listou (`changes`) e as interações de Windows Forms substituídas (`interactions`, `[{interaction, replacement, detail}]`). Uma linha por ciclo; um porte refeito a substitui. |
| `cycle.decision_kind` | banco do Samwell | Gravado pelo porte com o `kind` do manifesto no commit de origem (`console` ou `winforms`), tanto no porte concluído quanto no bloqueado. |
| `cycle_attempt.stage`: `migration`, `validation` | banco do Samwell | `migration` é o porte: uma retomada nessa etapa refaz o porte do início, na mesma pasta. Um porte concluído passa a tentativa a `validation`, onde o ciclo espera a verificação (F09-T06); uma retomada em `validation` não refaz o porte. |
| `cycle_attempt.failure_code` do porte: `CONSOLE_CONVERSION_BLOCKED`, `PORT_FAILED`, `PORT_SOURCE_CHANGED`, `AUTOMATION_INVALID`, `AI_INVALID_PORT`, `AI_PATCH_NOT_APPLIED`, `PORT_CHECK_FAILED` e os códigos do módulo de IA (`AI_*`) | banco do Samwell | A tentativa do bloqueio fecha `failed` com `CONSOLE_CONVERSION_BLOCKED`. `PORT_FAILED`: falha operacional (git, banco), repetível. Finais: `PORT_SOURCE_CHANGED` (a pasta da automação mudou na ponta depois do commit de origem, ou o commit de origem saiu da branch), `AUTOMATION_INVALID` (a automação fora do índice da ponta, ou o manifesto inválido), `AI_INVALID_PORT` (o relatório da IA fora do formato), `AI_PATCH_NOT_APPLIED` (o patch da resposta não se aplica) e `PORT_CHECK_FAILED` (a candidata reprovada nas conferências do porte). |
| `cycle.justification` de `CONSOLE_CONVERSION_BLOCKED` | banco do Samwell | `CONSOLE_CONVERSION_BLOCKED: <kind> <name>[ at <location>]: <reason>`, um trecho por item de `blockers`, separados por `; `. `<kind>` é `control`, `interaction` ou `dependency` (MI-03). |
| `cycle.evidence` de `CONSOLE_CONVERSION_BLOCKED` | banco do Samwell | `{code, block_ref, summary, blockers: [{kind, name, location, reason}]}`. A ref de bloqueio é criada como na avaliação, com o mesmo conteúdo e o código `CONSOLE_CONVERSION_BLOCKED`. |
| `cycle.justification` `port failed: <code>: <message>` e `cycle.evidence` `{code, stage: "migration", attempts}` | banco do Samwell | Ciclo encerrado `failed` pelo porte: uma falha final, ou a terceira falha repetível da etapa. A justificativa da avaliação mantém a forma `assessment failed: …`. |
| `DRACARYS_DATA_DIR/samwell/migration/<date>/port` (`monorepo`, `ai-<n>`) | pasta do Samwell | Área isolada do porte do ciclo. `monorepo` é um clone de `DRACARYS_MONOREPO_URL` (buscado de novo quando já é um repositório), com a branch local `migration/<automation>/<12>` recriada na ponta de `SAMWELL_BASE_BRANCH` e limpa a cada tentativa; é o diretório de trabalho do CLI de IA. `.git/info/exclude` recebe `bin/`, `obj/`, `.vs/` e `TestResults/`, para a saída de um build não entrar na candidata. `ai-<n>` é a saída da IA da tentativa `n` (o log do CLI e o `ai.patch`), fora do clone. |
| commit de base | porte do Samwell | A ponta de `SAMWELL_BASE_BRANCH` no início do porte, pai da candidata, para a publicação (F09-T07) criar a branch a partir da ponta. O porte só segue quando o commit de origem é ancestral da ponta e a árvore da pasta da automação é a mesma nos dois. |
| commit da candidata | clone do porte | Commit local na branch `migration/<automation>/<12>`, com autor e committer `Samwell <samwell@dracarys.localhost>`, sem assinatura e sem hooks, e a mensagem `samwell: port <automation> to <target> on <profile>`, seguida de `Source commit: <sha>` e do resumo da IA (cortado em 2000 bytes). É o commit que a verificação (F09-T06) confere. |
| conferências do porte | porte do Samwell | Depois da IA, o Samwell grava `kind: console` e `profile` igual a `SAMWELL_TARGET_PROFILE` no manifesto quando a IA não os gravou (`json.stringify`: compacto e com as chaves ordenadas) e confere a candidata: alguma mudança, todas dentro da pasta da automação; o manifesto válido, com `kind`, `profile`, `result: file` e os pares `--dracarys-parameters {parameters}` e `--dracarys-result {result}` em `arguments`; o projeto do manifesto presente, SDK-style, com `OutputType` `Exe` e um único `TargetFramework`, igual a `SAMWELL_TARGET_DOTNET`; nenhum projeto da pasta fora do SDK-style, com TFM `-windows`, com framework legado ou com `UseWindowsForms` ou `UseWPF` em `true`. |
| bloco `<dracarys-port automation="<a>" folder="<pasta>" project="<projeto>" kind="<kind>" commit="<12>" target="<netX.Y>" profile="<perfil>">` | prompt do porte | Os dados do porte. Cada linha é uma dependência `replaceable` da avaliação: `{kind, name, version, project, replacement, detail}`, em JSON com `<` e `>` escritos como `\u003c` e `\u003e`. No máximo 40000 bytes de linhas; as demais viram uma linha `{"omitted": <n>}`. No modo API, os arquivos da pasta seguem em blocos `<dracarys-file>`, como no Gendry. |
| `{"status": "ported", "summary", "changes": [...], "interactions": [{"interaction", "replacement", "detail"}], "patch"}` e `{"status": "blocked", "summary", "blockers": [{"kind", "name", "location", "reason"}]}` | resposta da IA no porte | O relatório do porte, lido do texto, de um bloco `json` ou do primeiro `{` ao último `}`. `replacement` é `argument`, `configuration`, `output` ou `exit_code`; um porte de Windows Forms lista pelo menos uma interação. `patch` é o diff unificado do modo API, aplicado com `git apply` no clone; no modo CLI, o CLI altera o clone e o `patch`, quando vem, também é aplicado (um patch já aplicado conta como aplicado). Fora do formato, `AI_INVALID_PORT`. |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| tipos `PortSettings` (`base_branch`, `monorepo_url`, `target_dotnet`, `target_profile`, `ai`, `work_dir`), `PortTarget` (`cycle_id`, `attempt`, `automation_id`, `source_commit`), `PortSource` (`automation_id`, `folder`, `manifest`, `project`, `kind`, `source_commit`, `base_commit`, `code`, `message`), `PortInteraction`, `PortBlocker`, `PortReport` (`status`, `summary`, `changes`, `interactions`, `blockers`, `patch`), `PortParse`, `PortProject`, `PortTree`, `PortResult` (`outcome`: `ported`, `blocked` ou `failed`; `retry`, `code`, `message`, `source_kind`, `base_commit`, `candidate_commit`, `files`, `report`) | `samwell/lib/migration.mh` | A configuração do porte (sem credencial), a automação e a tentativa, a origem lida na ponta, o relatório da IA, os arquivos da candidata e o resultado. |
| `tool PortRules`, `tool PortAi`, `tool PortRecords`, `tool MigrationPort` (`perform`, que nunca lança); `prompt PortAiInstructions`, `prompt PortAiApiPatch`, `prompt PortAiTask` | `samwell/lib/migration.mh` | As regras puras (conferências, justificativa, evidência, mensagem do commit), a IA do porte (prompt, bloco e leitura do relatório), a gravação em `migration_port` e o porte no clone. |
| `CycleOutcome.Ported`; `CyclePaths.port`, `CyclePaths.port_copy`; tipos `StageFailure` (`retry`, `code`, `message`) e `CycleBlock` (`code`, `ref`, `justification`, `evidence`) | `samwell/lib/cycle.mh` | O desfecho da passada com o porte concluído, a área do porte e as formas comuns da falha e do bloqueio de uma etapa. |
| `CycleRules`: `stage_of`, `stage_word`, `ported_line`, `stage_failed_line`; `CycleRecords.set_kind`; `MigrationCycle`: `port`, `port_settings`, `port_copy`, `port_target`, `stage_failed` | `samwell/lib/cycle.mh` | O porte no ciclo. `stage_failed_line` e `stage_failed` substituem `assessment_failed_line` e `assessment_failed`; `blocked_line` passa a receber o código, `abandoned_line` e `failed_justification`, a etapa, e `block`, um `CycleBlock`. |

#### Mensagens e linhas de log

| Nome | Onde | O que é |
|---|---|---|
| `migration cycle <date>: ported automation <a> (<kind>) at commit <12> to <netX.Y>: candidate <12> over <12> on the local branch migration/<a>/<12>, <n> files changed, <k> interactions replaced` | log do `samwell` (info) | Porte concluído; o ciclo segue para a verificação. `<kind>` é o da origem; os commits são a candidata e o commit de base. Com 1, o substantivo fica no singular. |
| `migration cycle <date>: the cycle ends blocked with CONSOLE_CONVERSION_BLOCKED (<ref>): <justificativa>` | log do `samwell` (warn) | A IA declarou a conversão inviável (MI-03). A linha da avaliação passa a citar o código do bloqueio da mesma forma. |
| `migration cycle <date>: port failed (attempt <n>, failure <k> of 3): <code>: <message>; next try in 60 s`; `migration cycle <date>: port failed; the cycle ends failed: <code>: <message>` | log do `samwell` (error) | As formas das linhas da avaliação, com a palavra `port`. |
| `the AI port report is invalid: <problemas>` | mensagem de `AI_INVALID_PORT` | Os problemas, sem repetir texto da resposta: `the answer has no JSON object with a status`, `status must be ported or blocked`, `the summary is missing`, `a blocked answer needs a non-empty blockers array`, `blocker <n> is not an object`, `blocker <n>: kind must be control, interaction or dependency`, `blocker <n> needs a name`, `blocker <n> needs a reason`, `blocker <n>: location must be a string`, `changes must be an array of strings`, `interactions must be an array`, `interaction <n> is not an object`, `interaction <n> needs the interaction`, `interaction <n>: replacement must be argument, configuration, output or exit_code`, `a Windows Forms port must list the interactions it replaced`, `the patch must be a string`, `the patch is not a unified diff`. |
| `the candidate fails the checks of the port: <problemas>` | mensagem de `PORT_CHECK_FAILED` | `the port changed nothing`; `changes outside <pasta>: <caminhos>`; `<manifesto>: <problemas do contrato>`; `<manifesto>: kind must be console`; `<manifesto>: profile must be <perfil>`; `<manifesto>: arguments must carry --dracarys-parameters {parameters} and --dracarys-result {result}`; `<projeto>: the project of the manifest is not in the candidate`; `<projeto> is not an SDK-style project`; `<projeto> targets <monikers -windows>`; `<projeto> still targets <monikers legados>`; `<projeto> sets UseWindowsForms` (ou `UseWPF`); `<projeto> must have one TargetFramework, <netX.Y> (found: <monikers>)`; `<projeto> must have OutputType Exe`. |
| `<pasta> changed on <branch> after the source commit <12> (tip <12>)`; `the source commit <sha> is not in <branch> (tip <12>)` | mensagens de `PORT_SOURCE_CHANGED` | A reserva vale para o commit de origem; o ciclo termina `failed`, e a seleção de outro dia parte do commit novo. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| modo de porte do CLI de IA simulado: arquivos `port-exit`, `port-files/`, `port-delete` e `port-answer`; `SamwellWorld`: `port_file`, `port_delete`, `port_answer`, `port_report`, `port_invoices`, `winforms_automation`, `console_project`; linha `ports: <json>` de `tests/fixtures/samwell-cycle.mh` | `src/agents/tests/` | Quando o prompt tem o bloco `<dracarys-port`, o script sai com o código de `port-exit`, ou copia `port-files/` para a pasta de trabalho, apaga os caminhos de `port-delete` e responde com `port-answer` (sem ele, um relatório `ported` sem interações). `winforms_automation` comita `legacy-invoices` como Windows Forms em .NET Framework 4.8 (projeto, formulário e `Program.cs`); `console_project` é o projeto convertido; `port_invoices` prepara a IA simulada para convertê-la (o projeto, um `Program.cs` novo, o formulário removido e o relatório com a data de referência como argumento). |
| `MigrationTest` | `samwell/tests/migration.test.mh` | Apoio do arquivo de teste do porte. |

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
| `tool IssueTemplate` (`label`, `failure_code`, `title`, `failure_data`, `body`, `reproduce`, `observed`, `expected`, `code`, `block`, `is_for`; `field_names`, `yaml`, `scalar`, `parse`, `add_pair` e `unquote` foram para `FailureData` na F08-T01), `tool DrogonIssues` (`github`, `raven`, `monorepo`, `pending`, `find_command`, `last_success`, `find`, `open_issue`, `record`, `attempt_output`, `unnotified`, `payload`, `notify`); tipos `OpenedIssue`, `IssueNotice` | `drogon/lib/issues.mh` | Modelo da issue e abertura sem duplicidade (F07-T02, F07-T03) e registro da entrega `RegisterIssue`. |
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

## Nomes acrescentados na Fase 08

Nomes criados a partir de 2026-12-07 pelo Gendry e pela abertura de PR pelo Three-Eyed Raven.

### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `GENDRY_AI_RETRY_HTTP` | variável do Gendry | Lista de status HTTP do fornecedor de IA que se repetem até `GENDRY_MAX_ATTEMPTS`; padrão `503` (decisão do usuário de 2026-12-07, F08-T05). |
| `in_progress`, `in_review`; `pr` | `state` e `pr` do conteúdo da reserva do Gendry (`refs/dracarys/reservations/issue-<n>`) | Estados da reserva (F08-T02): `in_progress`, renovada pelo dono a cada TTL/3 e vencida `GENDRY_RESERVATION_TTL` depois de `renewed_at`; `in_review`, com `pr` (o número do PR, inteiro), que não vence. |
| `refs/dracarys/fetched/<ref sem refs/>` | ref local na cópia de quem lê uma reserva | Espelho da ref remota lida por `Reservations.read` (`git fetch +<ref>:<espelho>`, sem `FETCH_HEAD`). Nunca sobe ao remoto; uma reserva não pode ficar sob `refs/dracarys/fetched`. |

### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `tool Reservations` (`identity`, `claim`, `renew`, `check`, `mark_in_review`, `release`; genéricas `read`, `create`, `swap`, `remove`; regras puras `encode`, `decode`, `decode_content`, `expired`, `renewal_due`, `decide`, `push_outcome`, `ttl_seconds`, `is_ref`, `is_instance`, `mirror`); tipos `Reservation`, `RefContent`, `RefChange`, `ReservationResult`; enums `ClaimAction` (`Create`, `Renew`, `TakeOver`, `InReview`, `Held`), `PushOutcome` (`Accepted`, `Conflict`, `Rejected`) e `ReservationOutcome` (`Reserved`, `TakenOver`, `Owned`, `Renewed`, `InReview`, `Held`, `Lost`, `Released`) | `common/reservations.mh` | Reservas por refs atômicas no monorepo (F08-T02): criação com `--force-with-lease=<ref>:`, renovação, troca de estado e tomada por compare-and-swap, conferência da posse pela instância e liberação por compare-and-swap. A ref é parâmetro: o Samwell usa as operações genéricas na Fase 09. |
| `Git.commit_empty_tree`, `Git.fetch_ref`, `Git.is_missing_remote_ref`, `Git.commit_message` | `common/git.mh` | Commit da árvore vazia com a mensagem (identidade própria, sem assinatura), fetch de uma ref para uma ref local sem `FETCH_HEAD` (`""` quando o remoto não a tem) e a mensagem de um commit. |
| `tool FailureData` (`heading`, `fields`, `section`, `yaml`, `scalar`, `parse`, `add_pair`, `unquote`, `double_quoted`, `plain`) | `common/issues.mh` | Formato do bloco `## Failure data` da issue de correção, escrito pelo Drogon e lido pelo Gendry. Uma só fonte para as regras de aspas e de leitura. |
| `tool FixIssue` (`read`, `problem`, `value`, `catalog_ids`, `is_enabled`), tipo `FixIssueReading` (`ok`, `data`, `problem`) | `gendry/lib/issue.mh` | Leitor da issue no Gendry (F08-T01). Ordem dos problemas: `AUTOMATION_ID_MISSING`, `AUTOMATION_UNKNOWN` e o primeiro `FIELD_MISSING:<name>` entre `execution_id`, `executed_version` e `failure_code`. Valor em branco conta como ausente. |

### Apoio aos testes (reservas)

| Nome | Onde | O que é |
|---|---|---|
| `tests/fixtures/reservation-claim.mh` (`workflow ReservationClaim`, step `Claim`, entradas `clone` e `ref`) | `src/agents/tests/fixtures/` | F08-CA02: reserva a ref para a instância de `DRACARYS_INSTANCE_ID`, com TTL de `30m`, e imprime `claim: <outcome> <held>`. O teste roda dois processos ao mesmo tempo. Só para testes. |
| `ReservationFixture` (`git`, `origin`, `clone`, `remote_sha`, `remote_message`, `refuse_pushes`, `race`, `claim_line`, `failure`) | `common/tests/reservations.test.mh` | Origem bare local, uma cópia por instância, leitura direta da origem e corrida entre dois processos. |

### IA (F08-T03)

Nomes criados em 2026-12-07 pela integração com IA (`common/ai.mh`). O Gendry a usa com o prefixo `GENDRY`, e o Samwell vai reaproveitá-la na Fase 09 com o prefixo `SAMWELL`.

#### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `<PREFIX>_AI_MODE`, `_AI_PROVIDER`, `_AI_MODEL`, `_AI_RETRY_HTTP`, `_AI_API_URL`, `_AI_TEST_COMMAND` | `AiConfig.variables(prefix)` | Conjunto de variáveis de IA de um agente. Elas são validadas em conjunto por `AiConfig.problems`: o fornecedor tem de pertencer ao modo (`CLI`: `claude`, `codex`, `copilot`, `test`; `API`: `anthropic`, `openai`); a chave do fornecedor escolhido tem de estar presente; o modelo é obrigatório no modo `API`; o comando de teste vale só para `test` e é obrigatório com ele. |
| `GENDRY_AI_API_URL` | variável do Gendry | URL base da API no modo `API`. A Anthropic recebe em `<url>/v1/messages` e a OpenAI em `<url>/v1/responses`. Vazia, vale a URL pública do fornecedor (`https://api.anthropic.com` ou `https://api.openai.com`). Nos testes, aponta para o `FakeAiProvider`. |
| `GENDRY_AI_TEST_COMMAND` | variável do Gendry | Argv, em lista separada por vírgulas, que faz o papel da CLI de IA quando `GENDRY_AI_PROVIDER=test`. Recebe a tarefa pela entrada padrão, roda na cópia de trabalho e não recebe credencial nenhuma. Serve só para testes (a CLI simulada `src/tests/fake-ai/fake-cli.mh`). |
| valor `test` de `*_AI_PROVIDER` | modo `CLI` | Fornecedor de teste que roda `*_AI_TEST_COMMAND`. Não tem chave. |
| `enum AiResultKind` (`Succeeded`, `Credential`, `Repeatable`, `Final`) | `AiResult.kind` | Classe do desfecho, que orienta a política de falhas de F08-T04/T05. `Credential` interrompe a instância e não se repete. `Repeatable` conta tentativa até `GENDRY_MAX_ATTEMPTS`. `Final` encerra como falha da correção. |
| `AI_AUTH_FAILED` | `AiResult.code`, classe `Credential` | Chave ausente; HTTP 401 ou 403; ou falha de autenticação da CLI, encontrada nas últimas linhas do stderr ou do stdout (`partial stdout:`). |
| `AI_CLI_UNAVAILABLE` | `AiResult.code`, classe `Credential` | O executável da CLI não existe ou não inicia (`exit_code` `-2`). |
| `AI_CLI_FAILED` | `AiResult.code`, classe `Repeatable` | A CLI saiu com status diferente de zero sem sinal de autenticação. |
| `AI_TIMEOUT` | `AiResult.code`, classe `Repeatable` | A CLI estourou o timeout da tentativa (`exit_code` `-1`), ou a chamada HTTP estourou o prazo. |
| `AI_HTTP_ERROR` | `AiResult.code`, classe `Repeatable` ou `Final` | Status HTTP fora de 2xx, 401 e 403. É `Repeatable` quando o status está em `*_AI_RETRY_HTTP`. |
| `AI_TRANSPORT_ERROR` | `AiResult.code`, classe `Repeatable` | A API não respondeu (conexão recusada, DNS, TLS). |
| `AI_CWD_NOT_FOUND` | `AiResult.code`, classe `Final` | A cópia de trabalho não existe (`exit_code` `-3`). |
| `AI_INVALID_RESPONSE` | `AiResult.code`, classe `Final` | A resposta da API não traz texto, foi recusada ou foi cortada (`max_tokens`, `incomplete`, `failed`). |
| `AI_NO_PATCH` | `AiResult.code`, classe `Final` | A resposta da API não traz um diff unificado. |
| `AI_PATCH_NOT_APPLIED` | `AiResult.code`, classe `Final` | `git apply --check --recount` recusa o diff da API. Um diff que já está aplicado conta como sucesso. |
| resposta `{"summary": "...", "patch": "<diff unificado>"}` | texto do modelo no modo `API` | Formato pedido por `AiApiInstructions`. O leitor aceita também o JSON num bloco ```` ```json ````, um bloco ```` ```diff ```` ou ```` ```patch ````, ou um diff solto. |
| `<dracarys-issue number=".." automation=".." folder="..">`, `<dracarys-file path="..">`, `<dracarys-omitted>` | texto dos prompts | Delimitam como dados a issue e os arquivos da automação. Um `</dracarys-` vindo dos dados é neutralizado como `<\/dracarys-`. |
| `ai.patch`, `ai-cli.log`, `codex-answer.txt` | diretório de saída da tentativa, fora da cópia de trabalho | Diff da API aplicado com `git apply`; transcrição da CLI (`log:` do agente, truncada a cada tentativa); resposta final do Codex (`-o`). |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| tipos `AiSettings`, `AiIssue`, `AiFixRequest`, `AiJob`, `AiFile`, `AiFiles`, `AiReply`, `AiText`, `AiExchange`, `AiResult` (`ok`, `kind`, `code`, `message`, `summary`, `http_status`, `exit_code`, `patch_file`, `log_file`) | `common/ai.mh` | Configuração lida, pedido de correção, tarefa montada e resultado único dos dois modos. |
| `tool Ai` (`fix`, `propose`, `check`, `is_inside`) | `common/ai.mh` | Entrada da integração: monta a tarefa a partir da issue e chama a CLI ou a API. A saída não pode ficar dentro da cópia de trabalho. |
| `tool AiConfig` (`modes`, `all_providers`, `providers`, `key_name`, `default_api_url`, `variables`, `problems`, `require_valid`, `settings`, `statuses`, `raw_or`) | `common/ai.mh` | Declaração, validação combinada e leitura das variáveis de IA de um prefixo. Lê só a chave do fornecedor escolhido, com `sensitive: true`. |
| prompts `AiCliTask`, `AiApiInstructions`, `AiApiTask`; `tool AiPrompt` (`fix_job`, `issue_block`, `files_block`, `neutral`, `attribute`, `body_limit`, `head`) | `common/ai.mh` | Tarefa da CLI, instruções e tarefa da API. O corpo da issue é cortado em 60000 caracteres. |
| `tool AiContext` (`files`, `file_limit`, `total_limit`, `walk`, `entries`, `skipped_dir`, `is_binary`, `read`, `relative`, `name`) | `common/ai.mh` | Arquivos da pasta da automação para o modo `API`, com limite de 64 KiB por arquivo e 256 KiB no total. |
| agentes `ClaudeCli`, `CodexCli`, `CopilotCli`, `TestCli`; `tool AiCli` (`propose`, `invoke`, `transcript_file`, `answer_file`, `model_args`, `removed_credentials`, `program`, `arguments`) | `common/ai.mh` | Um agente por CLI, com os args de F00-T13, `cwd` na cópia, `timeout` da tentativa, `retry: { max_attempts: 1 }` e `env_remove` com as credenciais do `Shell` menos a chave do fornecedor. |
| `tool AiApi` (`propose`, `body`, `max_tokens`, `anthropic_version`, `endpoint`, `headers`, `has_key`, `key`, `post`, `json_of`, `text`, `anthropic_text`, `openai_text`, `incomplete_reason`, `joined`, `error_message`) | `common/ai.mh` | Chamada à Messages API da Anthropic ou à Responses API da OpenAI, com a chave lida no ponto de uso. |
| `tool AiAnswer` (`parse`, `is_diff`, `with_newline`, `json_reply`, `parse_json`, `braces`, `fenced`, `diff_from`) | `common/ai.mh` | Leitor da resposta do modelo, sem efeitos. |
| `tool AiPatch` (`file`, `write`, `apply`, `not_applied`, `git`) | `common/ai.mh` | Grava o diff fora da cópia e o aplica com `git apply --recount`. |
| `tool AiFailure` (`succeeded`, `failure`, `http_kind`, `http`, `transport`, `cli`, `detail`, `exit_status`, `last_lines`, `tail_lines`, `is_auth_failure`) | `common/ai.mh` | Classificação pura das falhas nas quatro classes. |
| `GendryConfig.require_valid` | `gendry/validate.mh` | Validação de partida do Gendry: `Config.problems` mais `AiConfig.problems("GENDRY", …)`. |

#### Mensagens

| Nome | Onde | O que é |
|---|---|---|
| `<PREFIX>_AI_PROVIDER: expected format: one of <list> in <mode> mode`, `<KEY>: missing (required by the AI provider <p>)`, `<PREFIX>_AI_MODEL: missing (required in API mode)`, `<PREFIX>_AI_TEST_COMMAND: missing (required by the AI provider test)`, `<PREFIX>_AI_TEST_COMMAND: only for the AI provider test` | `invalid configuration at startup: …` | Problemas da combinação de IA. |
| `<provider>: HTTP <status>: <message>`, `<provider>: <erro de transporte ou problema da resposta>`, `<provider> CLI: <resumo>`, `<provider>: the answer has no unified diff: …`, `the patch does not apply: …`, `<KEY>: missing` | `AiResult.message` | Texto do desfecho, sem credenciais. |
| `AI: the provider <p> does not belong to the mode <m>`, `AI: the provider test needs a test command`, `AI: the working copy and the output directory are required`, `AI: the output directory must be outside the working copy`, `AI: the test command is empty` | falha de `Ai.check` | Erro de uso da integração, não de IA. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `tests/fixtures/ai-propose.mh` (`tool AiProposeFixture`, `workflow AiPropose`, step `Propose`, linha `ai-result: <json>`) | `src/agents/tests/fixtures/` | Chama `Ai.fix` num processo com ambiente controlado e imprime o resultado. Só para testes. |
| `AiFixture`, `AiProcess`, `AiServer` (porta `18793`) | `common/tests/ai.test.mh` | Cópia git do monorepo de teste, CLIs falsas no `PATH` que imprimem cwd, args e os nomes das credenciais recebidas, e o `FakeAiProvider` iniciado a partir do build local. |

### Abertura de PR (F08-T07)

Nomes criados em 2026-12-07 pela skill `OpenPullRequest` do `raven-a2a-gendry` e pela parte de PRs do cliente do GitHub (F08-E06, F08-E07).

| Nome | Onde | O que é |
|---|---|---|
| entrada de `OpenPullRequest` do Gendry: `notification_id`, `monorepo`, `issue_number`, `source_branch`, `target_branch`, `validated_commit`, `description`, `checks`; saída `{status: "opened", number, url}`, `{status: "revalidate"}` ou `{status: "retry", reason}` | skill A2A `OpenPullRequest` do `raven-a2a-gendry` | Contrato da skill. `url` é a página do PR (`html_url`). `opened` e `revalidate` ficam registradas na notificação e voltam iguais numa entrega repetida; `retry` não fica registrada. `notification_id`, `source_branch`, `target_branch`, `validated_commit`, `description` e `checks` já estavam previstos; `monorepo` e `issue_number` completam a entrada. |
| `checks`: `name`, `status` (`passed`, `failed`, `skipped`), `summary?` | entrada de `OpenPullRequest` | Verificações da candidata que entram no PR: nome em uma linha (por exemplo `build` ou `validation changed-layout`), situação (enum, anunciado no Agent Card) e resumo opcional. De 1 a 50 itens. O Raven não recusa um `failed`: mostra-o no PR. |
| `source_branch` na forma `fix/<issue_number>-<automation>` | entrada de `OpenPullRequest` | A branch pertence à issue (F08-T04, etapa 6); o Raven recusa outra forma. |
| título `Fix #<issue>: <primeira linha da descrição>` (ou `Fix #<issue>`); corpo com `Fixes #<issue>.` e as seções `## Description`, `## Checks` (uma linha `- **<status>** <name>: <summary>` por verificação) e `## Candidate` (branch, commit validado e notificação) | PR aberto pelo Raven | O vínculo com a issue usa a palavra-chave do GitHub (`Fixes`), que liga o PR à issue e a fecha no merge para a branch padrão. A descrição é cortada por linha em 50000 bytes, com a marca `_(The rest was cut by the Three-Eyed Raven.)_`; o título e os resumos, por palavra, com `...`. |
| serviço `raven-a2a-gendry` | `src/tests/e2e/compose.test.yml` (F08-T08) e implantação | `mhl serve a2a --addr :8711 raven/a2a-gendry`, com o token do Gendry em `MHL_SERVE_TOKEN` (o mesmo valor de `GENDRY_RAVEN_TOKEN`) e `RAVEN_DB`, `DRACARYS_MONOREPO`, `GITHUB_API_URL` e `RAVEN_GITHUB_TOKEN`. O nome já constava em `VARIABLES.md`. |
| `pull_request` gravada com `INSERT OR REPLACE` | banco do Raven | Uma linha por PR, com a última candidata confirmada para ele: um PR recuperado para um novo commit da mesma branch (depois de `revalidate`) leva a linha para esse commit. A linha só é escrita enquanto a notificação está `received`. |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `GitHub.branch_ref_call`, `open_pulls_call`, `create_pull_call`, `perform`, `succeeded`, `is_transient`, `already_exists`, `outcome_text`, `ref_sha`, `pull_of`, `pulls_of`, `side_field`, `owner`, `is_branch`, `branch_segment`; tipos `GitHubPull` (`number`, `html_url`, `state`, `title`, `body`, `head`, `head_label`, `head_sha`, `base`, `user`) e `GitHubCall` (`method`, `path`, `query`, `body`) | `common/github.mh` | Parte de PRs e refs de branch do cliente (F08-E06). As chamadas são dados (`GitHubCall`), e `perform` devolve a resposta de qualquer status: o 404 da branch e o 422 "A pull request already exists" são respostas para quem chama. Transitória (`is_transient`): transporte, 408, 429, 5xx e o 403 de rate limit. |
| `tool RavenPullRequests` (configuração `monorepo`, `github`, `operation`; do Gendry `answer_fix`, `check_fix`, `fix_problems`, `fix_request`, `fix_payload`, `fix_title`, `fix_body`, `check_line`; regras comuns `candidate_problems`, `check_problems`, `max_checks`, `is_commit`, `is_fix_branch`, `summary_line`, `unheading`, `one_line`, `fit_words`, `fit_lines`, `grow`, `title_limit`, `summary_limit`, `description_limit`; núcleo `answer`, `resolve`, `max_calls`, `is_final`, `call_of`, `decide`, `waits`, `after_branch`, `after_search`, `after_create`, `is_candidate_pull`, `in_context`, `record`, `answer_of`, `is_answered`, `output_of`, `retry_or_fail`, `retry`, `pull_requests`); tipos `OpenPullRequestInput`, `OpenPullRequestOutput` (`status`, `number`, `url`, `reason`), `PullRequestCheck` (`name`, `status`, `summary`), `PullRequestRequest` (`sender`, `notification_id`, `monorepo`, `issue_number`, `source_branch`, `target_branch`, `validated_commit`, `title`, `body`, `payload`), `PullRequestDecision` (`step`, `number`, `url`, `reason`); enums `PullRequestCheckStatus` (`passed`, `failed`, `skipped`) e `PullRequestStep` (`CheckBranch`, `FindOpen`, `Create`, `FindCreated`, `Opened`, `Revalidate`, `Retry`, `Failed`) | `raven/lib/pull-requests.mh` | Abertura ou recuperação do PR (F08-T07). As decisões depois de cada resposta do GitHub são puras (`decide`). O núcleo (`answer`) recebe um `PullRequestRequest` de qualquer remetente; o Samwell monta o seu na Fase 09. |
| `export workflow OpenPullRequest` (step `Open`, var `answer`) | `raven/a2a-gendry/OpenPullRequest.mh` | Skill A2A do servidor `raven-a2a-gendry`. A saída é a resposta inteira (`output: answer`), para que `revalidate` não leve `number` nem `url`. |

#### Mensagens

| Nome | Onde | O que é |
|---|---|---|
| `OpenPullRequest refused: …` (`monorepo <m> is not DRACARYS_MONOREPO`, `notification_id must be a UUID`, `source_branch must be a branch name`, `target_branch must be a branch name`, `source_branch and target_branch must differ`, `validated_commit must be a full commit SHA (40 or 64 hexadecimal digits)`, `description must not be empty`, `checks must have from 1 to 50 items`, `checks[<i>].name must not be empty`, `issue_number must be an integer greater than or equal to 1`, `source_branch must be fix/<n>-<automation>`), `notification <id> was already received with other data` | tarefa `failed` do `raven-a2a-gendry` | Recusa definitiva da skill. |
| `GitHub <method> /repos/<owner>/<repo><path>: HTTP <status>: <message>` ou `…: <erro de transporte>`; `GitHub GET /repos/<owner>/<repo>/pulls: a pull request already exists for <source> into <target>, but none is open`; `transient database failure: …` | `reason` da resposta `retry` de `OpenPullRequest` | Falha do lado do Raven (banco ocupado; GitHub inalcançável, 401, 403, 408, 429 ou 5xx): o remetente reenvia o mesmo `notification_id`. A mesma forma, com outro status, é a mensagem da tarefa `failed`. |
| `branch <b> was not found`, `branch <b> points to <sha>, not to <commit>` | `reason` da decisão `Revalidate` | Fica na decisão interna; a resposta é só `{status: "revalidate"}`. |
| `GitHub: a pull request needs a title`, `GitHub: branch <b> cannot go in a path`, `GitHub: the response is not a git ref`, `GitHub: the response is not a pull request`, `GitHub: the response is not a list of pull requests` | falhas de `common/github.mh` | Nenhuma traz o token. |
| `OpenPullRequest: the step <s> makes no GitHub call`, `OpenPullRequest: the step <s> is not recorded`, `OpenPullRequest: the GitHub calls did not end in 4 calls` | falhas de `raven/lib/pull-requests.mh` | Erros de programação, fora do fluxo normal. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `PullFixture` (`monorepo`, `notification`, `commit`, `other_commit`, `branch`, `input`, `request`, `repo`, `reset`, `response`, `transport`, `ref`, `not_found`, `pull`, `url`, `open_pull`, `pulls`, `created`, `already_exists`, `status`, `walk`, `call_text`, `search`, `notifications`, `pull_rows`, `receive`, `opened`, `answer_of`, `port`, `token`, `github_token`, `base`, `environment`, `start`, `send`, `settle`, `a2a_input`, `view`, `statuses`) | `raven/tests/pull-requests.test.mh` | Respostas no formato do FakeGitHub, o percurso das chamadas com respostas prontas (`walk`) e um `mhl serve a2a` real sobre `raven/a2a-gendry` na porta 18792, com o GitHub num endereço sem resposta. |

### Fluxo de correção (F08-T04/T05)

Nomes criados em 2026-12-07 pelo fluxo de correção do Gendry e pela política de falhas da IA (F08-E04).

#### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `closing` | valor de `fix_attempt.stage` | Etapa final, retomável, de uma tentativa que já tem destino: `details.closing` diz qual (`in_review`, `fix_failed` ou `release`). Cada ação é idempotente, então um reinício repete a etapa sem duplicar comentário nem label. |
| `issue.body_version` | coluna do banco do Gendry | Versão do corpo da issue: o SHA-1 do blob git do corpo (`git hash-object`). Com `insufficient_data`, evita reler os comentários enquanto o corpo não muda. |
| `fix_attempt.details`: `automation`, `base_sha`, `folder`, `project`, `profile_id`, `build_tool`, `ai_summary`, `build` (`status`, `summary`), `candidate_id`, `round`, `execution_id`, `validation_summary`, `notification_id`, `pr_number`, `pr_url`, `closing`, `fix_failed`, `last_error` (`code`, `message`, `at`) | JSON da tentativa | O que cada etapa grava para a seguinte e para a retomada. `fix_failed: true` marca a tentativa que fechou a issue com `dracarys:fix-failed`: a contagem de `GENDRY_MAX_ATTEMPTS` recomeça depois dela. Uma tentativa encerrada com `RESERVATION_LOST` sem `closing`, ou seja, antes da etapa de encerramento, fica fora da contagem (decisão do usuário de 2026-12-07). `last_error` é a última falha transitória de uma tentativa que segue aberta. |
| `<!-- dracarys:insufficient-data body-version=<sha1> -->` | marcador no comentário de dados insuficientes | Um comentário por versão do corpo: qualquer instância procura o marcador nos comentários antes de comentar (CO-05). |
| `<!-- dracarys:fix-failed instance=<id> attempt=<n> -->` | marcador no comentário de falha da correção | Torna o comentário da causa idempotente na retomada da etapa `closing`. |
| `candidate-<issue>-<NN>` (`NN` com dois dígitos, o número da tentativa); `candidate-<issue>-<NN>-<instância>` quando outro arquivo já ocupa o nome | `candidate.id` e `candidates/<id>.tar` | Referência imutável à candidata (`candidate-42-01` da fixture). O arquivo é criado de forma exclusiva (`ln`); se o nome já existir com outro conteúdo, de outra instância, o sufixo da instância desfaz o conflito. |
| `<candidate>-v<round>` | `Idempotency-Key` de `POST /v1/internal/validations` e `validation.idempotency_key` | Uma chave por rodada de validação da candidata; `revalidate` abre a rodada seguinte. |
| `Gendry <gendry@dracarys.localhost>`; mensagem `Fix #<n> (<automation>): <primeira linha do resumo da IA>` | commit da candidata | Identidade própria, sem assinatura nem hooks (`--no-gpg-sign --no-verify`). |
| verificações `build` e `validation <profile>` | `checks` do `OpenPullRequest` | A compilação local (`passed`, `failed` ou `skipped` quando o perfil usa `msbuild` fora do Windows) e a validação da candidata pelo Drogon. |
| `DRACARYS_DATA_DIR/gendry/base`, `gendry/control`, `gendry/issues/<n>/{monorepo,control,body.txt}`, `gendry/issues/<n>/attempt-<k>/{ai,build}`; `candidates/.tmp-<id>-<instância>.tar` | diretório de dados do Gendry | Cópia base (catálogo do índice na branch base), repositório de controle do loop (renovações), cópia de trabalho e repositório de controle de cada issue, arquivo temporário do corpo, saída da IA e da compilação de cada tentativa, e o arquivo temporário da candidata antes do link exclusivo. |
| `FIX_NO_CHANGE`, `FIX_OUTSIDE_AUTOMATION`, `FIX_INTERRUPTED`, `VALIDATION_FAILED`, `VALIDATION_TIMEOUT`, `VALIDATION_REFUSED`, `HANDOFF_REFUSED`, `REVALIDATE_LIMIT`, `RESERVATION_LOST`, `CANDIDATE_CONFLICT`, `BUILD_UNAVAILABLE`, `API_UNAVAILABLE`, `GITHUB_FAILED`, `GITHUB_UNAVAILABLE`, `GITHUB_UNAUTHORIZED`, `CREDENTIAL_MISSING`, `FIX_ERROR`; e os já existentes `BUILD_FAILED`, `GIT_TRANSIENT`, `GIT_PERMANENT`, `AUTOMATION_UNKNOWN`, `INVALID_MANIFEST` e os `AI_*` | `fix_attempt.failure_code`, `details.last_error.code` e `FixResult.code` | Causa da falha de uma tentativa. A classe de cada código (`FixFailureKind`) decide a ação da política de falhas (F08-T05). |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `tool FixRules` (`fix_label`, `in_progress_label`, `in_review_label`, `fix_failed_label`, `entry`, `branch`, `reservation_ref`, `candidate_id`, `two_digits`, `validation_key`, `max_rounds`, `insufficient_marker`, `failed_marker`, `has_marker`, `insufficient_reason`, `insufficient_comment`, `failed_comment`, `commit_message`, `first_line`, `outside`, `parameters`, `json_object`, `failure`, `of_ai`, `classify`, `coded`, `has_code`, `github`, `http_status`, `is_git_auth`, `action`, `resume_stage`, `answer`, `refusal`, `description`, `checks`, `payload`, `inline`, `block`); enums `FixEntry` (`Proceed`, `Insufficient`, `Ignore`, `Skip`), `FixFailureKind` (`Credential`, `Repeatable`, `Final`, `Transient`, `Halt`, `Lost`), `FixAction` (`NextAttempt`, `FixFailed`, `Release`, `Defer`, `Halt`, `Abandon`), `FixAnswer` (`Opened`, `Revalidate`, `Refused`, `Waiting`); tipo `FixFailure` (`kind`, `code`, `message`) | `gendry/lib/fix-rules.mh` | Regras puras do fluxo: entrada da issue (ordem da #45), nomes, marcadores, textos dos comentários, classificação das falhas e ação da política de falhas, etapa de retomada, resposta do Raven e montagem do pedido de PR. |
| `tool FixRecords` (`save_issue`, `set_state`, `issue`, `columns`, `attempt`, `open_attempt`, `open_attempts`, `attempts`, `last_attempt`, `used`, `next_number`, `start_attempt`, `move`, `note`, `to_closing`, `close`, `reopen`, `candidate`, `add_candidate`, `validation`, `request_validation`, `started_validation`, `update_validation`, `handoff`, `add_handoff`, `answer_handoff`, `answered`, `field`, `nullable`) | `gendry/lib/fix-records.mh` | Gravações do fluxo no SQLite do Gendry (`issue`, `fix_attempt`, `candidate`, `validation`, `handoff`). Cada escrita de etapa só vale para a tentativa aberta. |
| `tool FixPaths` (`root`, `base`, `control`, `issue`, `work`, `issue_control`, `attempt`, `candidates`), `tool FixCopy` (`control`, `prepare`, `refresh`, `is_repository`, `empty`, `index`, `read_json`, `body_version`, `publish_candidate`, `place`), `type FixBuildResult` (`status`, `summary`), `tool FixBuild` (`argv`, `build`), `tool FixApi` (`request_validation`, `execution`, `url`, `failure`, `exchange`, `json_of`) | `gendry/lib/fix-work.mh` | Os efeitos de uma tentativa: caminhos, cópia de trabalho e repositórios de controle, versão do corpo, candidata exclusiva, compilação e cliente da API (validação e execução). As falhas saem com o código no início da mensagem. `FixCopy.is_repository` só aceita uma cópia cujo diretório git é o dela mesma: uma cópia quebrada é clonada de novo, e o git nunca desce para um repositório em volta. |
| `type FixSettings`; `enum FixOutcome` (`Ignored`, `InsufficientData`, `Skipped`, `InReview`, `Waiting`, `Deferred`, `FixFailed`, `Released`, `Lost`); `type FixResult` (`outcome`, `issue_number`, `attempt`, `code`, `message`, `stop`); `type FixContext`; `type FixMove`; `type FixStageChange` (`patch`, `closing`, `code`, `message`, `reopen`, `outcome`, `instance`, `branch`, `provider`, `reserved`); `type FixScreen` (`result`, `data`, `automation`); `tool FixConfig` (`read`); `tool FixCatalog` (`refresh`); `tool Fix` (a API do loop: `process`, `resume`, `apply_answer`, `look`, `standing`, `open_issues`, `answered_issues`, `renew_open`; a entrada: `enter`, `screen`, `insufficient`, `claim`, `resume_attempt`; as etapas: `drive`, `step`, `stage`, `at_reservation`, `at_branch`, `at_ai`, `at_verification`, `at_candidate`, `at_validation`, `poll_validation`, `at_publication`, `at_handoff`, `apply`, `at_closing`, `close_in_review`, `close_failed`, `close_released`; a política: `after_failure`, `policy`, `defer`, `abandon`, `problem`; o GitHub do fechamento: `label`, `unlabel`, `comment_once`, `tolerate`; os dois registros: `record_stage`, `record_outcome`, e a nota da linha de uma etapa, `stage_note`; e `context`, `work`, `issue_control`) | `gendry/lib/fix.mh` | O fluxo de correção (F08-T04) e a política de falhas (F08-T05). `stop: true` pede ao loop que não pegue issue nova até reiniciar. Toda escrita de etapa de uma tentativa passa por `record_stage`, e todo fim de passada (decisão sobre a issue ou falha) por `record_outcome`: são os dois pontos em que entrariam os eventos, se a Fase 12 (uma proposta) for retomada. |
| `Git.reset_branch`, `stage_all`, `commit_staged`, `archive`, `remote_ref`, `hash_object` | `common/git.mh` | Branch recriada a partir de um commit, com a cópia limpa; arquivos alterados no índice; commit do índice com identidade própria; `git archive` do commit inteiro; SHA de uma ref remota (`""` sem ela); SHA-1 do blob de um arquivo. |
| `Deliveries.record_as` | `common/deliveries.mh` | Grava a entrega com um `notification_id` dado, para que o `handoff` e a entrega levem o mesmo id escrito antes. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `tests/fixtures/gendry-fix.mh` (`tool GendryFixFixture`, `workflow GendryFix`, step `Run`, linha `fix-result: <json>`) | `src/agents/tests/fixtures/` | Roda o fluxo de correção de uma issue num processo com ambiente controlado e imprime o `FixResult`. Só para testes. |
| `FixWorld` (FakeGitHub na porta `18796`, API na `18797`, `raven-a2a-gendry` na `18798`; `github_port`, `api_port`, `raven_port`, `github_url`, `api_url`, `raven_url`, `monorepo_url`, `serve_token`, `gendry_token`, `github_dll`, `api_dll`, `unavailable`, `probe`, `start_dotnet`, `stop_process`, `start`, `start_raven`, `stop`, `seed_catalog`, `complete_validation`, `commands`, `create_issue`, `edit_issue`, `remove_label`, `repository`, `issue`, `labels`, `comments`, `environment`, `run_fixture`), `FixScripts` (`tests_root`, `git`, `origin`, `ref`, `ai_script`, `ai_mode`, `lines`, `dotnet`, `build_exit`, `settings`, `body`) | `tests/gendry-support.mh` | O mundo do processo de teste: monorepo bare servido pelo FakeGitHub, API de validação sobre o banco de teste do Drogon, servidor A2A do Raven, `dotnet` falso e o comando de IA de teste. O script da IA lê o modo em `<root>/ai.mode` (`fix`, `none`, `outside`, `fail`, `auth`) e grava `ai.calls`, `ai.cwd`, `ai.env` (só os nomes das credenciais que recebeu) e, com `ai.snapshot`, `state-at-ai.json`; o `dotnet` falso grava `calls.log` e sai com `build.exit`. |
| `DRACARYS_TEST_ABSENT_K9Q2_TOKEN` | `FixScripts.settings` | Nome de credencial do Raven que nunca existe: os testes no processo mostram que a falta do token para a instância (`CREDENTIAL_MISSING`, `stop`). Só para testes. |
| `tool FixFlowFixture` | `gendry/tests/fix.test.mh` | Origem bare local, reserva da issue #42 e tentativa 1 na etapa `branch`, para os testes das etapas no processo. |
| `tool FixProcessFixture` | `gendry/tests/fix-process.test.mh` | Sobe o `FixWorld` por `describe`, roda uma passada da fixture e lê a reserva na origem. |

### E2E do Gendry (F08-T08)

Nomes criados em 2026-12-07 pelos serviços do Gendry no compose de teste (F08-E08). São do E2E; nenhum entra no código dos agentes.

| Nome | Onde | O que é |
|---|---|---|
| serviços `gendry-a` e `gendry-b`, no perfil `gendry` do compose | `src/tests/e2e/compose.test.yml` | As duas instâncias do Gendry (CO-02, CO-10), que rodam o loop `gendry/gendry.mh` com `DRACARYS_INSTANCE_ID` `fixer-a` e `fixer-b`, os nomes das instâncias na fixture. Fora do perfil, o stack sobe sem elas, para que o Gendry não pegue as issues dos outros cenários; o teste as sobe com `up -d --no-deps gendry-a gendry-b`. |
| volumes `gendry-a-data` e `gendry-b-data` | `src/tests/e2e/compose.test.yml` | O `DRACARYS_DATA_DIR` próprio de cada instância (`/var/lib/dracarys`), com o `GENDRY_DB`, as cópias em `gendry/` e o `--state-dir`. Por cima, cada instância monta só o `candidates/` do volume compartilhado `dracarys-data`, que a API e o Drogon leem. |
| serviço `validate-gendry` | `src/tests/e2e/compose.test.yml` | Validação de partida do Gendry com o ambiente das instâncias. Roda a cada `up`, mesmo sem o perfil. |
| serviço `prepare-candidates` | `src/tests/e2e/compose.test.yml` | Cria `candidates/` no volume `dracarys-data`: um subcaminho de volume precisa existir antes de ser montado. |
| serviço `fake-ai-provider`, imagem `dracarys/fake-ai-provider:test` | `src/tests/e2e/compose.test.yml` | O FakeAiProvider como serviço, em `http://fake-ai-provider:8080`. O nome de host já constava na tradução dos hosts do compose. |
| `token-raven-a2a-gendry` | `MHL_SERVE_TOKEN` do `raven-a2a-gendry` e `GENDRY_RAVEN_TOKEN` das instâncias no E2E | Segredo compartilhado de teste entre o Gendry e o servidor A2A do Raven para ele. |
| `RAVEN_A2A_GENDRY_PORT` (padrão `18711`) | `src/tests/e2e/compose.test.yml` | Porta do `raven-a2a-gendry` publicada em `127.0.0.1`, para os testes chamarem `OpenPullRequest` (MO-07, MO-08). |
| `FAKE_AI_PROVIDER_PORT` (padrão `18082`) | `src/tests/e2e/compose.test.yml` | Porta do `fake-ai-provider` publicada em `127.0.0.1`, para os testes escolherem o modo e lerem as chamadas pelo `/_control`. |
| `FAKE_CLI_MODE` (padrão `cli-success`) | ambiente do host do `docker compose up` | Modo do CLI simulado no `GENDRY_AI_TEST_COMMAND` das instâncias: `cli-success` ou `cli-failure`. Do mesmo modo, `GENDRY_RESERVATION_TTL` (padrão `30m` no E2E) pode vir do host, para encurtar a recuperação de CO-10. |
| `src/tests/e2e/compose.gendry-api.yml`; valores `fake-model` e `test-anthropic-key` | override do compose de teste | Põe as instâncias (e o `validate-gendry`) no modo API contra o `fake-ai-provider`: `GENDRY_AI_MODE=API`, `GENDRY_AI_PROVIDER=anthropic`, `GENDRY_AI_MODEL=fake-model`, `GENDRY_AI_API_URL=http://fake-ai-provider:8080`, `GENDRY_AI_TEST_COMMAND` vazio e `ANTHROPIC_API_KEY=test-anthropic-key`. Recriar uma instância com ou sem o override troca o modo (CO-08, CO-09). |

### Loop do Gendry (F08-T06)

Nomes criados em 2026-12-07 pelo loop do Gendry e pelos processos por issue, os workers (F08-E05). O loop e os workers escrevem linhas de log, como o loop do Drogon; a observabilidade da Fase 12 (eventos e status) é só uma proposta.

#### Contratos

| Nome | Onde | O que é |
|---|---|---|
| `gendry/gendry.mh` (`loop workflow Gendry`, step `Iterate`) | entrada do Gendry | O loop dos serviços `gendry-a` e `gendry-b`: `mhl run gendry/gendry.mh --env-file /dev/null --state-dir <do serviço>`, sem `--input` e sem `--resume`. |
| `gendry/worker.mh` (`workflow GendryWorker`, steps `Validate` e `Pass`); entradas `issue` (número) e `mode` (`process` ou `resume`, padrão `process`); `gendry/worker.input.json` | entrada do Gendry | O worker: uma passada do fluxo de correção sobre uma issue, iniciada pelo loop. `process` reserva a issue (ou retoma a tentativa aberta) com o catálogo do loop; `resume` só retoma a tentativa aberta da instância. O JSON descreve as entradas e diz ao loop onde está o `worker.mh`. |
| `DRACARYS_DATA_DIR/gendry/workers/<n>/` (`pid`, `state/`, `catalog.json` com `ids`, `result.json` com `issue_number`, `outcome`, `attempt`, `code` e `stop`); `DRACARYS_DATA_DIR/gendry/logs/<n>.log` | diretório de dados do Gendry | A pasta de um worker: o processo, o `--state-dir`, os ids do catálogo da branch base que o loop leu, e o fim da passada (o `FixOutcome` em texto, sem a mensagem, que fica no log). O log de cada issue acumula as saídas das passadas. O loop apaga a pasta quando o worker termina; o log fica. |
| `failed`, `died` | `outcome` de `result.json` e da linha de fim do worker | A execução do worker falhou (escrito pelo `on stop_failure`); o worker terminou sem resultado. |
| `gendry started (instance <id>, at most <n> workers); deliveries held by HTTP 401 released: <n>`; `issue #<n>: worker started (mode <process\|resume>[, attempt <k>])`; `issue #<n>: the worker did not start (mode <m>): <motivo>`; `issue #<n>: worker ended: <outcome> (attempt <k>, <code>); log <arquivo>`; `gendry stopped taking new issues after issue #<n> (<code>): …; the open attempts go on; restart the process to take new issues`; `gendry <fase> failed: <mensagem>` (`reap`, `renew`, `deliver`, `dispatch` ou `iteration`) | linhas de log do loop | A partida, cada worker que parte, não parte ou termina, a parada da entrada e a fase de uma volta que falhou. |
| `issue #<n>: attempt <k> started (automation <id>, branch <b>, reservation <ReservationOutcome>)`; `…: stage <etapa> (<nota>)`; `… ended: <handed off\|failed\|interrupted> (<code>)`; `…: failed in stage <etapa> (<code>, class <FixFailureKind>, action <FixAction>): …`; `…: AI finished: …` e `…: AI failed (<code>): …`; `…: candidate <id> created (commit <sha>)`; `…: validation of candidate <id> requested (command <id>)` e `… (command <id>) <succeeded\|failed\|timeout>`; `…: branch <b> pushed (commit <sha>)`; `…: OpenPullRequest recorded as delivery <id>`; `issue #<n>: delivery <id> (OpenPullRequest): <de> -> <para>: …`; `…: reservation <ref> renewed`, `… lost: …` e `… not renewed: …`; o desfecho da passada (`ignored`, `skipped (<held\|in_review\|fix_failed>, <ref>)`, `skipped after a failure`, `insufficient data`, `in review`, `waiting`, `deferred`, `fix failed`, `reservation released; no new issue until a restart`, `lost`); `issue #<n>: worker finished (<outcome>)` | linhas de log do fluxo (`FixLog`) | Toda linha sobre uma issue começa por `issue #<n>`, e dentro de uma tentativa por `issue #<n>: attempt <k>`. A mensagem passa por `Shell.summary`. `error` quando a instância para (falha de credencial ou `Halt`), `warn` numa falha, `info` no resto. Os desfechos que o loop repete a cada olhada saem uma vez por processo. |

#### Módulos MHL

| Nome | Onde | O que é |
|---|---|---|
| `tool GendryLoop` (`start`, `reset`, `max_cycles_variable`, `max_cycles`, `is_last`, `max_concurrent`, `iterate`, `failed`, `failed_line`, `reap`, `finished`, `end_line`, `end_level`, `stop_intake`, `stop_line`, `stopped`, `live`, `retry_after`, `holds`, `hold`, `is_held`, `renew`, `renewal_due`, `deliver`, `dispatch`, `resumable`, `intake_due`, `intake`, `candidates`, `take`, `launch`, `started_line`, `wait`); `memory LoopMemory`; `prompt GendrySchemaSql`; tipos `GendryReport`, `GendryDispatch`, `GendryHold` | `gendry/lib/loop.mh` | O corpo do loop e as regras puras: as quatro fases da volta, as esperas por desfecho (holds), a parada da entrada, a cadência da renovação (TTL/3) e da listagem (30 s, ou logo depois de um worker terminar) e as linhas de log do loop. |
| `tool GendryWorkers` (`root`, `folder`, `state_dir`, `pid_file`, `result_file`, `catalog_file`, `log_dir`, `log_file`, `worker_file`, `checked`, `is_number`, `numbers`, `base_name`, `launch`, `launch_argv`, `keep`, `alive`, `is_worker_line`, `ended`, `died`, `end_of`, `discard`, `catalog`, `write_result`); `tool WorkerProcess` (`start`, `pass`, `end_of`, `failed`); `memory WorkerMemory`; `schema GendryWorkerInput`; `type WorkerEnd` (`issue_number`, `outcome`, `attempt`, `code`, `stop`) | `gendry/lib/workers.mh` | Os workers: a pasta, a partida pelo `Shell` com só as credenciais do worker (`env_keep`), a vida pelo pid e pela linha de comando, o resultado e a limpeza; e o que o `worker.mh` roda. |
| `tool FixLog` (`outcome`, `repeating`, `of_outcome`, `started`, `of_started`, `stage`, `of_stage`, `ended`, `of_ended`, `renewal`, `of_renewal`, `failure`, `of_failure`, `ai_finished`, `of_ai`, `candidate`, `validation_requested`, `validation_finished`, `of_validation`, `pushed`, `delivery_recorded`, `delivery_changed`, `delivery_moved`, `of_delivery`, `line`, `head`, `tail`, `words`, `write_all`, `is_new`, `forget`); `memory FixLogMemory`; tipos `FixFacts` (`automation_id`, `ref`, `reason`, `pr_number`, `quiet`) e `FixLine` (`level`, `text`) | `gendry/lib/fix-log.mh` | As linhas de log do fluxo de correção, escritas por `Fix.record_stage`, `Fix.record_outcome`, pela política de falhas e pelas etapas. `Fix.record_outcome` recebe os `FixFacts` de cada desfecho. |

#### Apoio aos testes

| Nome | Onde | O que é |
|---|---|---|
| `GendryLogs` (`lines`, `matching`, `wait_for`), `GendryLoopWorld` (`loop_file`, `worker_file`, `environment`, `start_loop`, `run_worker`, `wait_exit`, `wait_stage`, `in_stage`, `wait_file`, `wait_renewal`, `renewed_at`, `kill`, `has_process`, `wait_gone`, `loop_state`, `kill_all`) | `tests/gendry-support.mh` | As linhas dos logs do loop e dos workers; as execuções do loop em segundo plano sobre o `FixWorld`, com o `dotnet` falso no `PATH`, e as esperas e os `kill` dos processos. |
| `tool GendryLoopTest`, `tool WorkerTest`, `tool FixLogTest` | `gendry/tests/gendry.test.mh`, `worker.test.mh`, `fix-log.test.mh` | Apoio dos testes do loop, dos workers e das linhas de log do fluxo. |

### E2E das correções (F08-T09)

Nomes criados em 2026-12-07 pelos cenários E2E do Gendry (F08-E09). São do E2E; nenhum entra no código dos agentes.

| Nome | Onde | O que é |
|---|---|---|
| `src/tests/e2e/fix.test.mh` (`tool GendryE2e`, `test fix_e2e`) | E2E | Os cenários CO-01 a CO-10, MO-07, MO-08 e IN-01 contra o stack de teste com as instâncias `gendry-a` e `gendry-b`, um `describe` por cenário, em segmentos que começam de um estado conhecido (instâncias e volumes descartados, FakeGitHub reiniciado, sem refs de reserva nem branches `fix/*` no remoto). |
| `src/tests/fake-ai/fake-cli.sh`; arquivos `/tmp/fake-ai-cli.cwd` e `/tmp/fake-ai-cli.github` do contêiner | `GENDRY_AI_TEST_COMMAND` das instâncias no E2E | Envoltório do CLI simulado no E2E: registra o diretório em que foi chamado (`pwd -P`) e, antes da edição, o estado do FakeGitHub (`GET /_control/state`), uma linha por chamada; roda `fake-cli.mh` e imprime o resumo sem as linhas do próprio `mhl` (`session:`, `step:`, `executed`). Sai com o código do `fake-cli.mh`. |
| `tests/fixtures/gendry-records.mh` (`tool GendryRecords`, `workflow GendryRecordsDump`, entrada `issue`); linha `gendry: <json>` com `instance`, `issues`, `attempts`, `candidates`, `validations`, `handoffs`, `deliveries`, `candidate_files` e, para uma issue, `log`, `work`, `ai_log`, `cli_cwd` e `cli_labels` | `src/agents/tests/fixtures/` | Leitura do SQLite e do volume de uma instância do Gendry, rodada dentro do serviço (`exec`, ou `run --rm --no-deps` com a instância parada). Não escreve nada. |
| chave `pull_requests` do dump `raven: <json>` | `tests/fixtures/raven-notifications.mh` | Os pull requests que o Raven abriu ou recuperou para o Gendry (tabela `pull_request`), ao lado de `notifications` e `links`. |
| colunas `operation`, `candidate_version_id`, `profile_id`, `idempotency_key` e `parameters` no dump `drogon: <json>` | `tests/fixtures/drogon-commands.mh` | Os dados de um comando de validação (CO-06), lidos ao lado dos que o dump já trazia. |

Nomes criados na mesma data pela correção que o E2E do CO-10 pediu: uma instância que volta depois de perder a reserva não envia o pedido de PR que tinha pendente (F08-CA10).

| Nome | Onde | O que é |
|---|---|---|
| `Deliveries.cancel(notification_id, reason, now)`; `error` `cancelled: <motivo>` | `common/deliveries.mh` | Encerra uma entrega `pending` sem enviá-la: `terminal`, com o motivo em `error`, e nunca mais devida. Uma entrega `sent` já está com o Raven e fica como está. |
| `FixRecords.pending_handoffs(number)` | `gendry/lib/fix-records.mh` | Os `notification_id` dos handoffs da issue que ainda esperam resposta. `Fix.abandon` cancela as entregas deles. |
| `FixLog.delivery_cancelled`, `FixLog.of_cancelled`; linha `issue #<n>: attempt <k>: OpenPullRequest delivery <id> cancelled (<code>): not sent` (`warn`) | `gendry/lib/fix-log.mh` | O pedido de PR pendente cancelado quando a tentativa perde a reserva. |
| `GendryLoop.lost_issues`, `GendryLoop.lost`, `GendryLoop.deliverable`; chave `lost` da `LoopMemory` | `gendry/lib/loop.mh` | As issues cuja reserva a última renovação achou perdida; a fase `deliver` não processa as entregas delas, nem as das issues com worker vivo. |
