# Fase 05: Execução de automações pelo Drogon

## Objetivo
Implementar os passos 1 a 5 do "Passo a passo do Drogon" na `solucao.md`. O Drogon:
- carrega o catálogo de automações e perfis;
- reserva comandos pendentes de automações habilitadas;
- fixa e materializa a versão;
- verifica a compatibilidade do perfil;
- compila;
- executa com timeout, retentativas e limite de simultaneidade;
- grava o resultado no próprio SQLite;
- classifica a falha.

A abertura de issue fica na Fase 07. Esta fase também monta o primeiro stack E2E em Docker.

## Dependências
- Fase 02: a API.
- Fase 03: os dublês e o monorepo de teste.
- Fase 04: a versão disponível publicada pelo Raven.

## Cenários cobertos
EX-01, EX-05, EX-06, EX-07, EX-08, EX-10 e MO-03. O IN-02 é coberto pela parte de reexecução, depois de integrar B.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F05-E01 | Catálogo: lê os manifestos e os perfis da versão disponível, grava `automation` e `profile` e marca `catalog` | `src/agents/common/automations.mh` |
| F05-E02 | Versões: fixa o SHA (refs do Raven ou candidata) e materializa em `work/<command>/` | `src/agents/drogon/versions.mh` |
| F05-E03 | Execução: reserva atômica em lote, compatibilidade do perfil, compilação, tentativas, timeout, `exec_all` e resultado | `src/agents/drogon/execution.mh` |
| F05-E04 | Triagem: classificação da falha (`transient`, `fixable` ou `no_action`) pelas listas de configuração | `src/agents/drogon/triage.mh` |
| F05-E05 | Ciclo do Drogon, com recuperação de comandos órfãos por prazo de reserva | `src/agents/drogon/drogon.mh` |
| F05-E06 | Imagem de desenvolvimento do Dracarys (versão 1 do Dockerfile) | `src/deployment/docker/Dockerfile` |
| F05-E07 | Stack E2E: gateway nginx, api, drogon, raven-sync, FakeGitHub, FakeTargetApp e serviços `validate-*` | `src/tests/e2e/compose.test.yml`, `src/tests/e2e/nginx.conf` |
| F05-E08 | Cenários EX e MO-03 no E2E | `src/tests/e2e/execution.test.mh` |

## Tarefas
- [ ] **F05-T01** Escrever o catálogo:
  - lê `automations/*/dracarys.json` e `profiles/*.json` do commit em `refs/dracarys/available`;
  - marca `enabled` conforme `DROGON_ENABLED_AUTOMATIONS` e `DROGON_ENABLED_PROFILES`;
  - grava tudo e atualiza a linha `catalog` com o commit e a data;
  - recarrega quando o commit disponível muda. (F05-E01)
- [ ] **F05-T02** Escrever a reserva atômica: um único `UPDATE command SET status='running', started_at=coalesce(...), reserved_until=?3 WHERE id IN (SELECT id … status='pending' AND automation_id IN (SELECT value FROM json_each(?1)) ORDER BY created_at LIMIT max(0, ?2 - (SELECT count(*) FROM command WHERE status='running' AND reserved_until > ?4))) RETURNING *`. O limite `DROGON_MAX_CONCURRENT` é global: ciclos sobrepostos somam no banco, e o SQLite serializa a instrução. O prazo cobre a compilação e todas as tentativas com carência, mais uma folga. Comandos de automações não habilitadas nunca são tocados. (F05-E03)
- [ ] **F05-T03** Escrever a fixação da versão:
  - comando `manual` ou `scheduled`: o SHA de `refs/dracarys/available` no momento da reserva;
  - comando `validation`: `candidates/<candidate_version_id>.tar`.

  Sem versão disponível, o comando volta para `pending` (complemento de MO-05). A materialização em `DRACARYS_DATA_DIR/work/<command>/source` usa `git archive` com `tar`, ou a extração do tar da candidata. `executed_version` recebe o SHA completo ou o id da candidata. (F05-E02)
- [ ] **F05-T04** Escrever a compatibilidade do perfil:
  - SO por `os.platform()`;
  - arquitetura por `os.arch()` e pelo perfil;
  - runtime instalado por `dotnet --list-runtimes`;
  - SDK por `dotnet --list-sdks`;
  - desktop exigido apenas no Windows com sessão interativa.

  Um perfil incompatível encerra o comando como `failed`, com `failure.code = PROFILE_INCOMPATIBLE` e a mensagem do requisito ausente, sem iniciar a automação (EX-06). (F05-E03)
- [ ] **F05-T05** Escrever a compilação: `dotnet build` (ou `publish`) do projeto do manifesto, fora do timeout da tentativa, limitada por `DROGON_BUILD_TIMEOUT`. Uma falha de compilação vira `failure.code = BUILD_FAILED`. (F05-E03)
- [ ] **F05-T06** Escrever a execução em lote com `cmd.exec_all`, um item por comando reservado, com `on_timeout: "result"`. O limite da tentativa é aplicado por item (F00-T06, revisto com o MHL 3.1.0). (F05-E03)
  - O lote passa `env_remove:` com a lista de credenciais do `Shell`: a automação não recebe as credenciais do Drogon.
  - No Linux, cada item roda `timeout -k <DROGON_TIMEOUT_GRACE> <DROGON_ATTEMPT_TIMEOUT> dotnet <dll> --dracarys-parameters <file> --dracarys-result <file>`. O GNU `timeout` encerra o grupo de processos e sai com 124, ou com 137 quando o processo ignora o SIGTERM e é morto após o `-k`. O GNU `timeout` não aceita `ms`: a duração vai em segundos com fração (`500ms` → `0.5s`); `timeout 500ms` sai com 125 (F00-T06).
  - A saída 124 ou 137 vira `TIMEOUT`.
  - O `timeout:` do `exec_all` é só uma rede de segurança, maior que a tentativa mais a carência. Se ela disparar, só o item que estourou volta com `timed_out: true` e fica com `TIMEOUT`, seguindo a política de repetição. Os demais itens mantêm o próprio resultado.
  - No Windows, o `timeout:` do `exec_all` com `on_timeout: "result"` é o próprio timeout da tentativa (F11-T04).
  - Cada tentativa grava uma linha em `attempt`.
  - Uma falha com código em `DROGON_RETRY_FAILURES` volta para uma nova tentativa, até `DROGON_MAX_ATTEMPTS` (a tentativa inicial conta). O status continua não terminal entre as tentativas.
  - O status final é `succeeded` ou `failed`, com `result` no formato do OpenAPI e `finished_at`.
- [ ] **F05-T07** Escrever a triagem:
  - um código em `DROGON_ISSUE_FAILURES` vira `fixable`, marcado para a Fase 07;
  - um código em `DROGON_RETRY_FAILURES` que esgotou as tentativas vira `transient`;
  - os demais viram `no_action`.

  A classificação fica em `command.failure_class`. (F05-E04)
- [ ] **F05-T08** Escrever o ciclo `drogon.mh`, um `workflow` comum (o Drogon não é daemon; o agendador do sistema operacional o acorda):
  - o primeiro step valida a configuração (`require_valid`), aplica o esquema e ativa o WAL;
  - recupera os comandos `running` com `reserved_until` vencido: a tentativa em aberto vira `interrupted`, e o comando volta para `pending` se ainda tiver tentativas, ou `failed` com `INTERRUPTED`;
  - roda catálogo, reserva, execução e triagem, e encerra quando não há o que reservar;
  - a entrada opcional `automation` (com `parameters`) é o disparo agendado da Fase 06;
  - o diretório `work/<command>` é removido depois de o resultado ser gravado. (F05-E05)
  - No E2E, o teste dispara o ciclo como o crontab faria (`docker compose exec drogon mhl run drogon/drogon.mh …`), sem esperar o minuto do `supercronic`.
- [ ] **F05-T09** Escrever a primeira versão do Dockerfile, ainda sem empacotamento:
  - estágio de build da API com o SDK 11;
  - estágio final com o runtime ASP.NET Core 11, o SDK de `DRACARYS_DOTNET_SDK_VERSION`, os runtimes de `DRACARYS_DOTNET_RUNTIMES`, git, `coreutils` (`timeout`), `tzdata` (para o `CRON_TZ` do `supercronic`), `mhl` 3.1.0 e a extensão SQLite em bundle (de `src/deployment/extensions.pin.json`, ao lado do binário do `mhl`);
  - `.dockerignore` excluindo `.mhl/`, `bin/` e `obj/`;
  - usuário não-root.

  A imagem do E2E usa `--platform linux/amd64` para casar com `linux-dotnet8-x64`, ou o perfil `linux-dotnet8-arm64` em execução nativa. (F05-E06)
- [ ] **F05-T10** Escrever o `compose.test.yml`:
  - `nginx` como gateway externo, fora da imagem;
  - `api`, `drogon`, `raven-sync`, `fake-github` e `fake-target-app`;
  - `validate-drogon` e `validate-raven` com `service_completed_successfully`;
  - volume nomeado para os bancos, o monorepo e o trabalho;
  - variáveis da fixture: limite 1, máximo de 2 tentativas, timeout de 2 s, `retry: [TIMEOUT, APPLICATION_UNAVAILABLE]` e `open_issue: [ELEMENT_NOT_FOUND]`.

  O construtor do monorepo roda em um serviço de preparação. (F05-E07)
- [ ] **F05-T11** Escrever os cenários E2E EX-01, EX-05, EX-06, EX-07 (com `controlled-slow` e as duas datas), EX-08 (`persistent-timeout`), EX-10 (`unavailable`) e MO-03 (A retido pela barreira enquanto o Raven sincroniza B). Escrever também a parte de reexecução do IN-02: integrar B à `main` do repositório de teste, sincronizar e executar de novo. (F05-E08)
- [ ] **F05-T12** Documentar o head-of-line do lote `exec_all` com limite maior que 1 e fechar na `solucao.md` os pontos "evidências a capturar" e "falhas elegíveis para retentativa", ou deixá-los registrados como decisão provisória.

## Resultado esperado
Pelo gateway, Operações solicita uma execução, o Drogon executa a automação na versão fixada e a API devolve o resultado da mesma execução. O processamento respeita habilitação, perfil, simultaneidade, timeout e tentativas, e a falha recebe uma classificação.

## Critérios de aceite
- **F05-CA01 (EX-01)**
  - Dada `extract-orders` habilitada, com perfil compatível e versão A sincronizada,
  - quando Operações envia `POST /v1/executions` pelo nginx e consulta o `Location`,
  - então o comando foi gravado no SQLite, o Drogon executou a automação diretamente e a consulta devolve `status: succeeded`, `executed_version` igual ao SHA de A e os `data` da fixture.
- **F05-CA02 (EX-05)**
  - Dados comandos pendentes de A (`extract-orders`) e de B (`extract-orders-audit`), com só A habilitada,
  - quando o Drogon busca trabalho,
  - então só o comando de A é processado, e o de B continua `pending`.
- **F05-CA03 (EX-06)**
  - Dado um perfil que exige um runtime ou uma arquitetura ausentes na instância,
  - quando o Drogon verifica o perfil,
  - então a automação não inicia, e o resultado traz `PROFILE_INCOMPATIBLE` com o requisito ausente.
- **F05-CA04 (EX-07)**
  - Dados o limite 1 e dois comandos, o primeiro preso pela barreira de `controlled-slow`,
  - quando o Drogon processa,
  - então há no máximo uma execução `running` por vez, a segunda só começa depois da primeira e cada resultado traz os dados da sua data.
- **F05-CA05 (EX-08)**
  - Dados o timeout de 2 s, o máximo de 2 tentativas e `persistent-timeout`,
  - quando a execução roda,
  - então há duas linhas de tentativa com `TIMEOUT`, e o comando termina `failed` com `attempts: 2`.
- **F05-CA06 (EX-10)**
  - Dada a aplicação `unavailable`,
  - quando a execução falha e se esgotam as tentativas,
  - então o resultado traz `APPLICATION_UNAVAILABLE` e `failure_class = transient`, e nenhum comando fica marcado para abrir issue.
- **F05-CA07 (MO-03)**
  - Dada uma execução iniciada em A e retida pela barreira, com o remoto recebendo B,
  - quando o Raven sincroniza B e um novo comando é processado,
  - então a execução retida termina com `executed_version = A`, e a nova usa B.
- **F05-CA08 (IN-02, reexecução)**
  - Dada uma automação que falhava em A,
  - quando B é integrado à `main`, o Raven sincroniza e Operações executa de novo,
  - então a nova execução usa B e conclui, e a execução anterior conserva `executed_version = A` e o resultado original.
- **F05-CA09**
  - Dado um ciclo do Drogon encerrado durante uma execução,
  - quando um ciclo posterior roda depois do prazo da reserva,
  - então o comando órfão é recuperado conforme F05-T08, e nenhum comando fica preso em `running`.
  - Dados dois ciclos sobrepostos e `DROGON_MAX_CONCURRENT=1`, só um comando fica `running` por vez.

## Verificação
```sh
mhl lint src/agents && mhl test src/agents
docker compose -f src/tests/e2e/compose.test.yml up -d --build
mhl test src/tests/e2e/execution.test.mh
```

## Fora do escopo e pendências
- A abertura de issue e a notificação ao Raven ficam na Fase 07.
- O agendamento fica na Fase 06.
- A execução de candidatas fica na Fase 08.
- EX-02 (Windows Forms) fica na Fase 11.
- O IN-02 completo, com o PR integrado, depende da Fase 08.
