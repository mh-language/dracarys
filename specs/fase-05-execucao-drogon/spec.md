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
| F05-E01 | Catálogo: lê o índice `dracarys.json` da versão disponível e os manifestos e os perfis que ele lista, grava `automation` e `profile` e marca `catalog` | `src/agents/common/automations.mh` |
| F05-E02 | Versões: fixa o SHA (refs do Raven ou candidata) e materializa em `work/<command>/` | `src/agents/drogon/lib/versions.mh` |
| F05-E03 | Execução: reserva atômica, compatibilidade do perfil, compilação, tentativas, timeout e resultado gravado com a reserva conferida | `src/agents/drogon/lib/execution.mh` |
| F05-E04 | Triagem: classificação da falha (`transient`, `fixable` ou `no_action`) pelas listas de configuração | `src/agents/drogon/lib/triage.mh` |
| F05-E05 | Loop contínuo do Drogon e processo de execução por comando, com recuperação de comandos órfãos por prazo de reserva | `src/agents/drogon/drogon.mh`, `src/agents/drogon/worker.mh` |
| F05-E06 | Imagem de desenvolvimento do Dracarys (versão 1 do Dockerfile) | `src/deployment/docker/Dockerfile` |
| F05-E07 | Stack E2E: gateway nginx, api, drogon, raven-sync, FakeGitHub, FakeTargetApp e serviços `validate-*` | `src/tests/e2e/compose.test.yml`, `src/tests/e2e/nginx.conf` |
| F05-E08 | Cenários EX e MO-03 no E2E | `src/tests/e2e/execution.test.mh` |

## Tarefas
- [x] **F05-T01** Escrever o catálogo:
  - lê o índice `dracarys.json` da raiz do commit em `refs/dracarys/available` e só os manifestos e os perfis que ele lista, nos caminhos que ele dá; a automação pode ficar em qualquer pasta, e a pasta do manifesto é a pasta da automação;
  - confere que o id do índice é igual ao `id` do manifesto; um manifesto ou um perfil ausente ou inválido deixa de fora só aquela automação ou aquele perfil;
  - marca `enabled` conforme `DROGON_ENABLED_AUTOMATIONS` e `DROGON_ENABLED_PROFILES`;
  - grava tudo e atualiza a linha `catalog` com o commit e a data;
  - recarrega quando o commit disponível muda. Um commit sem índice, ou com o índice inválido, não carrega catálogo: o Drogon mantém o anterior e registra o erro uma vez. (F05-E01)

  Revista em 2026-12-06 com o índice do monorepo (decisão do usuário): antes, o catálogo lia `automations/*/dracarys.json` e `profiles/*.json`.
- [x] **F05-T02** Escrever a reserva atômica: um único `UPDATE command SET status='running', reserved_until=?3 WHERE id IN (SELECT id … status='pending' AND automation_id IN (SELECT value FROM json_each(?1)) ORDER BY created_at LIMIT max(0, ?2 - (SELECT count(*) FROM command WHERE status='running' AND reserved_until > ?4))) RETURNING *`. O limite `DROGON_MAX_CONCURRENT` é global e contado no banco, e o SQLite serializa a instrução, mesmo com processos de execução gravando ao mesmo tempo. O prazo cobre a compilação e todas as tentativas com carência, mais uma folga. Comandos de automações não habilitadas nunca são tocados. (F05-E03)
- [x] **F05-T03** Escrever a fixação da versão:
  - comando `manual`: o SHA de `refs/dracarys/available` no início do processo de execução, logo depois da reserva (decisão do usuário de 2026-12-06);
  - comando `validation`: `candidates/<candidate_version_id>.tar`.

  Sem versão disponível, o comando volta para `pending` (complemento de MO-05). A materialização em `DRACARYS_DATA_DIR/work/<command>/source` usa `git archive -o <arquivo>.tar` do índice, da pasta da automação que o índice aponta e dos perfis listados, e a extração do arquivo com o `bsdtar`, ou só a extração, no caso do tar da candidata, que traz o próprio índice (revisto em 2026-12-06 com o índice do monorepo). O `bsdtar` é o `tar` no Windows (decisão do usuário de 2026-12-06). `executed_version` recebe o SHA completo ou o id da candidata. (F05-E02)
- [x] **F05-T04** Escrever a compatibilidade do perfil:
  - SO por `os.platform()`;
  - arquitetura por `os.arch()` e pelo perfil;
  - runtime instalado por `dotnet --list-runtimes`;
  - SDK por `dotnet --list-sdks`;
  - desktop exigido apenas no Windows com sessão interativa.

  Um perfil incompatível encerra o comando como `failed`, com `failure.code = PROFILE_INCOMPATIBLE` e a mensagem do requisito ausente, sem iniciar a automação (EX-06). (F05-E03)
- [x] **F05-T05** Escrever a compilação: `dotnet build` (ou `publish`) do projeto do manifesto, fora do timeout da tentativa, limitada por `DROGON_BUILD_TIMEOUT`. Uma falha de compilação vira `failure.code = BUILD_FAILED`. (F05-E03)
- [x] **F05-T06** Escrever a execução de um comando, no processo de execução, com `cmd.exec` pelo `Shell` e `on_timeout: "result"` (F00-T06, revisto com o MHL 3.1.0). (F05-E03)
  - O `Shell` passa `env_remove:` com a lista de credenciais: nem o processo de execução nem a automação recebem as credenciais do Drogon.
  - No Linux, cada tentativa roda `timeout -k <DROGON_TIMEOUT_GRACE> <DROGON_ATTEMPT_TIMEOUT> dotnet <dll> --dracarys-parameters <file> --dracarys-result <file>`. O GNU `timeout` encerra o grupo de processos e sai com 124, ou com 137 quando o processo ignora o SIGTERM e é morto após o `-k`. O GNU `timeout` não aceita `ms`: a duração vai em segundos com fração (`500ms` → `0.5s`); `timeout 500ms` sai com 125 (F00-T06).
  - A saída 124 ou 137 vira `TIMEOUT`.
  - O `timeout:` do `cmd.exec` é só uma rede de segurança, maior que a tentativa mais a carência. Se ela disparar, a tentativa volta com `timed_out: true` e fica com `TIMEOUT`, seguindo a política de repetição.
  - No Windows, o `timeout:` do `cmd.exec` com `on_timeout: "result"` é o próprio timeout da tentativa (F11-T04).
  - Cada tentativa grava uma linha em `attempt`.
  - Uma falha com código em `DROGON_RETRY_FAILURES` volta para uma nova tentativa, até `DROGON_MAX_ATTEMPTS` (a tentativa inicial conta). O status continua não terminal entre as tentativas.
  - O status final é `succeeded` ou `failed`, com `result` no formato do OpenAPI e `finished_at`.
  - Cada gravação confere a reserva: `WHERE id = ? AND status = 'running' AND reserved_until = <o prazo recebido>`. Um processo que perdeu a reserva (comando recuperado como órfão) não altera o comando e registra o descarte no log.
- [x] **F05-T07** Escrever a triagem:
  - um código em `DROGON_ISSUE_FAILURES` vira `fixable`, marcado para a Fase 07;
  - um código em `DROGON_RETRY_FAILURES` que esgotou as tentativas vira `transient`;
  - os demais viram `no_action`.

  A classificação fica em `command.failure_class`. (F05-E04)
- [x] **F05-T08** Escrever o Drogon contínuo (decisão do usuário de 2026-12-06). (F05-E05)
  - **`drogon.mh`.** É um `loop workflow` sem `max` e sem `--resume`, como os demais agentes.
    - Valida a configuração (`require_valid`), aplica o esquema e ativa o WAL na partida.
    - Cada iteração:
      - recupera os comandos `running` com `reserved_until` vencido: a tentativa em aberto vira `interrupted`, e o comando volta para `pending` se ainda tiver tentativas, ou fica `failed` com `INTERRUPTED`;
      - recarrega o catálogo quando o commit disponível muda;
      - reserva até o número de vagas livres (F05-T02) e dispara um processo de execução por comando reservado, sem esperar por ele;
      - faz a triagem dos comandos terminados;
      - remove `work/<command>` e o `--state-dir` dos processos de execução que terminaram;
      - espera 2 s quando não houve trabalho.
    - `DRACARYS_MAX_CYCLES` encerra o loop com `break` nos testes.
  - **Disparo.** O processo de execução é lançado pelo `Shell` com `sh -c 'nohup mhl run drogon/worker.mh --input command=<id> … </dev/null >"$log" 2>&1 &'`, e o comando volta na hora (sonda `mhl-3.1.0/detach/`).
    - A saída vai para `DRACARYS_DATA_DIR/logs/worker/<command>.log`.
    - O processo parte com `--env-file` vazio e com um `--state-dir` próprio do comando.
    - Não recebe credenciais.
  - **`worker.mh`.** Fixa e materializa a versão, confere o perfil, compila, roda as tentativas e grava o resultado (F05-T03 a F05-T06), e termina.
    - Não roda `require_valid`, que exige os tokens. Valida só as variáveis que usa.
    - A vaga se libera quando ele grava o status terminal.
  - **E2E.** O Drogon roda como serviço contínuo, e o teste só envia comandos e consulta resultados.
- [x] **F05-T09** Escrever a primeira versão do Dockerfile, ainda sem empacotamento:
  - estágio de build da API com o SDK 11;
  - estágio final com o runtime ASP.NET Core 11, o SDK de `DRACARYS_DOTNET_SDK_VERSION`, os runtimes de `DRACARYS_DOTNET_RUNTIMES`, git, `bsdtar` (`libarchive-tools`), `coreutils` (`timeout`), `tzdata` (os fusos do sistema que as automações .NET leem), `mhl` 3.1.0 e a extensão SQLite em bundle (de `src/deployment/extensions.pin.json`, ao lado do binário do `mhl`);
  - `.dockerignore` excluindo `.mhl/`, `bin/` e `obj/`;
  - usuário não-root.

  A imagem do E2E usa `--platform linux/amd64` para casar com `linux-dotnet8-x64`, ou o perfil `linux-dotnet8-arm64` em execução nativa. (F05-E06)
- [x] **F05-T10** Escrever o `compose.test.yml`:
  - `nginx` como gateway externo, fora da imagem;
  - `api`, `drogon`, `raven-sync`, `fake-github` e `fake-target-app`;
  - `validate-drogon` e `validate-raven` com `service_completed_successfully`;
  - `drogon` com `init: true`, para o init do contêiner recolher os processos de execução (sem ele, viram zumbis: sonda `mhl-3.1.0/detach/`);
  - volume nomeado para os bancos, o monorepo e o trabalho;
  - variáveis da fixture: limite 1, máximo de 2 tentativas, timeout de 2 s, `retry: [TIMEOUT, APPLICATION_UNAVAILABLE]` e `open_issue: [ELEMENT_NOT_FOUND]`.

  O construtor do monorepo roda em um serviço de preparação. (F05-E07)
- [x] **F05-T11** Escrever os cenários E2E EX-01, EX-05, EX-06, EX-07 (com `controlled-slow` e as duas datas), EX-08 (`persistent-timeout`), EX-10 (`unavailable`) e MO-03 (A retido pela barreira enquanto o Raven sincroniza B). Escrever também a parte de reexecução do IN-02: integrar B à `main` do repositório de teste, sincronizar e executar de novo. (F05-E08)
- [x] **F05-T12** Fechar na `solucao.md` os pontos "evidências a capturar" e "falhas elegíveis para retentativa", ou deixá-los registrados como decisão provisória.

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
  - Dado um processo de execução encerrado à força durante uma execução,
  - quando o prazo da reserva vence,
  - então o loop recupera o comando órfão conforme F05-T08, e nenhum comando fica preso em `running`.
  - Um processo de execução que tenta gravar depois de perder a reserva não altera o comando.
- **F05-CA10 (vaga por comando)**
  - Dados `DROGON_MAX_CONCURRENT=2`, um comando retido pela barreira de `controlled-slow` e outros dois comandos que terminam rápido (por exemplo, com perfil incompatível, como em EX-06),
  - quando o Drogon processa,
  - então os dois rápidos terminam, um depois do outro, na vaga livre, enquanto o primeiro continua retido, e nunca há mais de dois `running`.
- **F05-CA11 (latência)**
  - Dado o Drogon ocioso,
  - quando Operações envia `POST /v1/executions`,
  - então o comando sai de `pending` em até 5 s.

## Verificação
```sh
mhl lint src/agents && mhl test src/agents
docker compose -f src/tests/e2e/compose.test.yml up -d --build
mhl test src/tests/e2e/execution.test.mh
```

## Fora do escopo e pendências
- A abertura de issue e a notificação ao Raven ficam na Fase 07.
- O agendamento saiu do escopo em 2026-12-06 (Fase 06 removida): um horário vem de um agendador externo que chama a API.
- A execução de candidatas fica na Fase 08.
- EX-02 (Windows Forms) fica na Fase 11.
- O IN-02 completo, com o PR integrado, depende da Fase 08.
