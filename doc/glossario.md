# Glossário de nomes: português → inglês

O código do Dracarys é escrito em inglês, por decisão do usuário de 2026-12-06, para dar ao projeto visibilidade internacional. A regra vale para todo o `src/`:
- identificadores, nomes de arquivos e pastas, comentários e testes;
- mensagens de log e de erro;
- tabelas, colunas e valores do SQLite;
- variáveis de ambiente.

Também vale para os contratos: a API HTTP, os códigos de falha, as skills A2A, as labels, as refs e o contrato da automação. A prosa de `doc/` e de `specs/` continua em português e cita os nomes em inglês. Os nomes dos agentes (Drogon, Three-Eyed Raven, Gendry, Samwell Tarly) não mudam.

Este glossário é a fonte única da correspondência entre os nomes. Antes de criar um nome novo de contrato, como uma variável, uma coluna, um código, uma rota ou uma skill, acrescente-o aqui. O registro do `progresso.md` anterior a 2026-12-06 é histórico e usa os nomes antigos.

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
| `src/implantacao/docker/modelos/drogon.crontab.modelo` | `src/deployment/docker/templates/drogon.crontab.template` |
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
| `drogon/execucao.mh` | `drogon/execution.mh` |
| `drogon/triagem.mh` | `drogon/triage.mh` |
| `drogon/agendador.mh` | `drogon/scheduler.mh` |
| `drogon/versoes.mh` | `drogon/versions.mh` |
| `raven/sincronizacao.mh` | `raven/sync.mh` |
| `raven/a2a-drogon/RegistrarIssue.mh` | `raven/a2a-drogon/RegisterIssue.mh` |
| `raven/a2a-gendry/AbrirPullRequest.mh` | `raven/a2a-gendry/OpenPullRequest.mh` |
| `raven/a2a-samwell/RegistrarRelease.mh` | `raven/a2a-samwell/RegisterRelease.mh` |
| `gendry/correcao.mh` | `gendry/fix.mh` |
| `samwell/selecao.mh` | `samwell/selection.mh` |
| `samwell/avaliacao.mh` | `samwell/assessment.mh` |
| `samwell/migracao.mh` | `samwell/migration.mh` |
| `samwell/publicacao.mh` | `samwell/publication.mh` |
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
| `DROGON_AGENDADOR_HABILITADO` | `DROGON_SCHEDULER_ENABLED` |
| `DROGON_FUSO` | `DROGON_TIME_ZONE` |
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
| `SAMWELL_PERFIS_VALIDACAO` | `SAMWELL_VALIDATION_PROFILES` |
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
| `origem`: `manual`, `agendada`, `validacao` | `origin`: `manual`, `scheduled`, `validation` |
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
| `resultado`, `classificacao_falha`, `agenda_chave` | `result`, `failure_class`, `schedule_key` |
| `tentativa`: `comando_id`, `numero`, `terminada_em`, `desfecho`, `codigo_falha`, `mensagem`, `codigo_saida` | `attempt`: `command_id`, `number`, `ended_at`, `outcome`, `failure_code`, `message`, `exit_code` |
| `perfil`: `so`, `versao_so`, `arquitetura`, `ferramenta_compilacao`, `requer_desktop`, `definicao`, `habilitado` | `profile`: `os`, `os_version`, `architecture`, `build_tool`, `requires_desktop`, `definition`, `enabled` |
| `automacao`: `tipo`, `caminho`, `manifesto`, `habilitada`, `versao_origem` | `automation`: `kind`, `path`, `manifest`, `enabled`, `source_version` |
| `catalogo`: `commit_sha`, `carregado_em` | `catalog`: `commit_sha`, `loaded_at` |

## Bancos do Raven, do Gendry e do Samwell

| Português | Inglês |
|---|---|
| Raven: `sincronizacao`, `notificacao`, `vinculo_issue_execucao`, `pull_request`, `release` | `sync_run`, `notification`, `issue_execution_link`, `pull_request`, `release` |
| Gendry: `issue`, `tentativa_correcao`, `candidata`, `validacao`, `encaminhamento`, `entrega` | `issue`, `fix_attempt`, `candidate`, `validation`, `handoff`, `delivery` |
| Samwell: `ciclo`, `dependencia_avaliada`, `tentativa_ciclo`, `validacao_migracao`, `publicacao`, `entrega` | `cycle`, `assessed_dependency`, `cycle_attempt`, `migration_validation`, `publication`, `delivery` |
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
| `AMBIENTE_VALIDACAO_INDISPONIVEL` | `VALIDATION_ENVIRONMENT_UNAVAILABLE` |
| `DIVERGENCIA` | `DIVERGENCE` |
| classificação: `transitoria`, `corrigivel`, `sem_acao` | `transient`, `fixable`, `no_action` |

## Contrato da automação e monorepo

| Português | Inglês |
|---|---|
| `--dracarys-parametros <arq>`, `--dracarys-resultado <arq>` | `--dracarys-parameters <file>`, `--dracarys-result <file>` |
| arquivo de resultado: `resumo`, `dados`, `falha.codigo`, `falha.mensagem` | `summary`, `data`, `failure.code`, `failure.message` |
| `automacoes/<id>/dracarys.json` | `automations/<id>/dracarys.json` |
| `perfis/<id>.json` | `profiles/<id>.json` |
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
| skill `RegistrarRelease` → `pendente` ou `consumida` | `RegisterRelease` → `pending` or `consumed` |
| campo `notificacao_id` | `notification_id` |

## GitHub

| Português | Inglês |
|---|---|
| labels `dracarys:correcao`, `dracarys:em-andamento`, `dracarys:em-revisao` | `dracarys:fix`, `dracarys:in-progress`, `dracarys:in-review` |
| `refs/dracarys/disponivel` | `refs/dracarys/available` |
| `refs/dracarys/catalogo/<automacao>/<versao>` | `refs/dracarys/catalog/<automation>/<version>` |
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
| chaves `relogio`: `antes_do_disparo`, `disparo`, `fuso` | `clock`: `before_trigger`, `trigger`, `time_zone` |
| chaves `instancia`: `automacoes_habilitadas`, `agendador_ativo`, `agenda` (`frequencia: diaria`, `horario_local`) | `instance`: `enabled_automations`, `scheduler_enabled`, `schedule` (`frequency: daily`, `local_time`) |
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
| migração: `publicacao-interrompida`, `resultado-divergente`, `duas-elegiveis`, `historico-migracao` | `interrupted-publication`, `divergent-result`, `two-eligible`, `migration-history` |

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
| Raven: `Sinc.sincronizar(cfg)`; Drogon: `trabalho/<comando>/fonte`; A2A: `interpretar(resposta)`, `processar` | `Sync.synchronize(cfg)` (não `run`, que o MHL 3.1.0 não aceita como método de tool), em `raven/sync-tools.mh`; `work/<command>/source`; `interpret(response)`, `process` |
| testes E2E: `execucao.test.mh`, `sincronizacao.test.mh`, `correcao.test.mh`, `migracao.test.mh`, `implantacao.test.mh`, `agendamento.test.mh` | `execution.test.mh`, `sync.test.mh`, `fix.test.mh`, `migration.test.mh`, `deployment.test.mh`, `scheduling.test.mh` |
| Raven: `Sinc.estado_copia(dir)` → `ausente`, `valida`, `corrompida`; `Sinc.versao_disponivel(dir)` | `Sync.copy_state(dir)` → `missing`, `valid`, `corrupt`; `Sync.available_version(dir)` |
| entrada do ciclo do Drogon `automacao` (`--input automacao=<id>`) | `automation` (`--input automation=<id>`), hoje entrada de `drogon/enqueue.mh` |
| `agenda_chave = <automacao>@<AAAA-MM-DDTHH:MM local>` | `schedule_key = <automation>@<YYYY-MM-DDTHH:MM local>` |
| `Agendador.disparo(pedido)` → `registrar`, `ignorar_desabilitado`, `ignorar_automacao` | `Scheduler.trigger(request)` → `record`, `skip_disabled`, `skip_automation` |
| `common/a2a.mh`: `enviar(destino, skill, entrada, id_notificacao)`, `consultar(destino, tarefa)` | `send(target, skill, input, notification_id)`, `get_task(target, task)` |
| entrada de `OpenPullRequest`: `id_notificacao`, `branch_origem`, `branch_destino`, `commit_validado`, `descricao`, `verificacoes` | `notification_id`, `source_branch`, `target_branch`, `validated_commit`, `description`, `checks` |
| conteúdo da reserva do Gendry: `{instancia, reservada_em, renovada_em, estado, pr?}` | `{instance, reserved_at, renewed_at, state, pr?}` |
| conteúdo da reserva do Samwell: `{instancia, automacao_id, commit_origem, destino, reservado_em}` | `{instance, automation_id, source_commit, target_framework, reserved_at}` |
| label `dracarys:correcao-falhou` (Fase 08) | `dracarys:fix-failed` |
| `DROGON_VERSOES_MIGRADAS` (opção provisória da F09-T06) | `DROGON_MIGRATED_VERSIONS` |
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
| marcador de parâmetro `{data_local}` | `{local_date}` |
| automação de exemplo `extrair-pedidos-legado` | `extract-orders-legacy` |
| Drogon, restrições de `command`: `comando_operacao`, `comando_origem`, `comando_origem_da_operacao`, `comando_status`, `comando_parametros`, `comando_chave`, `comando_tentativas`, `comando_reserva` | `command_operation`, `command_origin`, `command_origin_of_operation`, `command_status`, `command_parameters`, `command_key`, `command_attempts`, `command_reservation` |
| Drogon, restrições de `command`: `comando_terminal`, `comando_resultado`, `comando_falha`, `comando_validacao`, `comando_issue`, `comando_classificacao`, `comando_agenda`, `comando_datas` | `command_terminal`, `command_result`, `command_failure`, `command_validation`, `command_issue`, `command_failure_class`, `command_schedule`, `command_dates` |
| Drogon, índices: `comando_fila`, `comando_prazo`, `comando_idempotencia`, `comando_agenda_chave` | `command_queue`, `command_deadline`, `command_idempotency`, `command_schedule_key` |
| desfechos de `attempt.outcome`: `concluida`, `falhou`, `interrompida` | `succeeded`, `failed`, `interrupted` |
| `delivery` (Drogon, Gendry, Samwell): `id_notificacao`, `operacao`, `payload`, `status`, `tarefa_a2a`, `tentativas`, `resposta`, `erro`, `criada_em`, `atualizada_em` | `notification_id`, `operation`, `payload`, `status`, `a2a_task`, `attempts`, `response`, `error`, `created_at`, `updated_at` |
| `delivery.operation`: `RegistrarIssue`, `AbrirPullRequest`, `RegistrarRelease`; índice `entrega_status` | `RegisterIssue`, `OpenPullRequest`, `RegisterRelease`; `delivery_status` |
| Raven, `sync_run`: `iniciada_em`, `terminada_em`, `status`, `branch`, `commit_sha`, `operacao_falha`, `erro`, `tentativas` | `started_at`, `ended_at`, `status`, `branch`, `commit_sha`, `failed_operation`, `error`, `attempts` |
| Raven, `sync_run.status`: `em_andamento`, `concluida`, `falhou`; índice `sincronizacao_status` | `in_progress`, `succeeded`, `failed`; `sync_run_status` |
| Raven, `notification`: `id_notificacao`, `remetente`, `operacao`, `payload`, `status`, `resposta`, `recebida_em`, `atualizada_em` | `notification_id`, `sender`, `operation`, `payload`, `status`, `response`, `received_at`, `updated_at` |
| Raven, `notification.status`: `recebida`, `registrada`, `aberto`, `revalidar`, `pendente`, `consumida` | `received`, `registered`, `opened`, `revalidate`, `pending`, `consumed` |
| Raven, `notification.sender`: `drogon`, `gendry`, `samwell`; restrições `notificacao_remetente`, `notificacao_status`; índice `notificacao_operacao` | mesmos valores; `notification_sender`, `notification_status`; `notification_operation` |
| Raven, `issue_execution_link`: `monorepo`, `issue_numero`, `execucao_id`, `id_notificacao`, `registrado_em`; índice `vinculo_issue_execucao_execucao` | `monorepo`, `issue_number`, `execution_id`, `notification_id`, `registered_at`; `issue_execution_link_execution` |
| Raven, `pull_request`: `monorepo`, `numero`, `url`, `issue_numero`, `branch_origem`, `branch_destino`, `commit_validado`, `id_notificacao`, `registrado_em` | `monorepo`, `number`, `url`, `issue_number`, `source_branch`, `target_branch`, `validated_commit`, `notification_id`, `registered_at` |
| Raven, índices de `pull_request`: `pull_request_candidata`, `pull_request_issue` | `pull_request_candidate`, `pull_request_issue` |
| Raven, `release`: `release_id`, `automacao_id`, `tag`, `commit_sha`, `versao`, `manifesto`, `status`, `tentativas`, `erro`, `id_notificacao`, `registrada_em`, `consumida_em` | `release_id`, `automation_id`, `tag`, `commit_sha`, `version`, `manifest`, `status`, `attempts`, `error`, `notification_id`, `registered_at`, `consumed_at` |
| Raven, `release.status`: `pendente`, `consumida`; índices `release_tag`, `release_status` | `pending`, `consumed`; mesmos nomes |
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
| Samwell, branch e tag de migração `migracao/<automacao>/<versao>` | `migration/<automation>/<version>` |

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
| `TestSupport.run_mhl_with_env`; fixtures `tests/fixtures/shell-env.mh`, `git-credential.mh`, `config-read.mh`; `DbTestWorkflow` | `src/agents/tests/`, `common/db.test.mh` | Apoio aos testes de processo com ambiente controlado. |

## Nomes acrescentados com o Drogon contínuo

Nomes criados em 2026-12-06, quando o Drogon passou a rodar de forma contínua, com um processo de execução por comando, e o disparo agendado passou a só enfileirar (decisão do usuário). Não têm forma em português.

| Nome | Onde | O que é |
|---|---|---|
| `drogon/worker.mh`, entrada `command` | `src/agents/drogon/` | Processo de execução de um comando: materializa, confere o perfil, compila, roda as tentativas e grava o resultado. Não recebe credenciais. |
| `drogon/enqueue.mh`, entradas `automation` e `parameters` | `src/agents/drogon/` | Disparo agendado: grava o comando `scheduled` com a `schedule_key` e termina. |
| `drogon-scheduler` | serviço do Compose | Roda o `supercronic` com o crontab do Drogon, sem as credenciais do Drogon. |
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
| `tool Sync`: `copy_state(dir)` (`missing`, `valid`, `corrupt`), `available_version(dir)`, `synchronize(cfg)`, `attempt(cfg, operation)`, `is_retryable(error, retry)`, `describe(outcome)` | `raven/sync-tools.mh` | Estado da cópia, versão disponível, ciclo de sincronização com as tentativas, uma tentativa a partir de uma operação, regra de retentativa e linha de log do ciclo. |
| tipos `SyncConfig` (`dir`, `url`, `branch`, `max_attempts`, `retry_failures`, `credential`, `timeout_variable`, `timeout`), `SyncAttempt` (`ok`, `operation`, `commit_sha`, `error`, `operations`), `SyncOutcome` (`run`, `status`, `commit_sha`, `failed_operation`, `error`, `attempts`, `available`, `operations`) | `raven/sync-tools.mh` | Entrada de `Sync.synchronize`, resultado de uma tentativa e resultado do ciclo. `credential` é o nome da variável do token, nunca o valor. |
| `tool SyncRuns`: `start`, `attempt`, `attempt_failed`, `succeed`, `record_failure`, `recover`, `interrupted`, `all` | `raven/sync-tools.mh` | Gravação do ciclo em `sync_run`: início, cada tentativa, cada tentativa que falha, conclusão, falha, fechamento dos ciclos interrompidos na partida e o texto desse fechamento. |
| `tool SyncLoop`: `start`, `config`, `config_from`, `copy_dir`, `cycle`, `max_cycles`, `is_last`, `wait`; `prompt RavenSchemaSql` | `raven/sync-tools.mh` | Apoio ao loop: validação e esquema na partida, configuração lida do ambiente, um ciclo, limite de ciclos e espera de `RAVEN_INTERVAL`. O `prompt` lê o `schema.sql` relativo ao arquivo. |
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
| `src/tests/e2e/repos/` | host, fora do git | Diretório padrão de `FAKE_GITHUB_REPOS_DIR` no host, montado em `/srv/git` no contêiner. |
| projeto `dracarys-e2e`; repositórios `fixtures/sync-mo-01`, `sync-mo-02`, `sync-mo-04-fetch`, `sync-mo-04-pull`, `sync-mo-05`, `sync-mo-06` | compose e E2E | Nome do projeto do Compose de teste e repositórios bare de cada cenário MO. |
