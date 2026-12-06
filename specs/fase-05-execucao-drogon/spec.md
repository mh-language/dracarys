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
| F05-E01 | Catálogo: lê os manifestos e os perfis da versão disponível, grava `automacao` e `perfil` e marca `catalogo` | `src/agentes/comum/automacoes.mh` |
| F05-E02 | Versões: fixa o SHA (refs do Raven ou candidata) e materializa em `trabalho/<comando>/` | `src/agentes/drogon/versoes.mh` |
| F05-E03 | Execução: reserva atômica em lote, compatibilidade do perfil, compilação, tentativas, timeout, `exec_all` e resultado | `src/agentes/drogon/execucao.mh` |
| F05-E04 | Triagem: classificação da falha (`transitoria`, `corrigivel` ou `sem_acao`) pelas listas de configuração | `src/agentes/drogon/triagem.mh` |
| F05-E05 | Loop do Drogon, com recuperação de comandos órfãos na partida | `src/agentes/drogon/drogon.mh` |
| F05-E06 | Imagem de desenvolvimento do Dracarys (versão 1 do Dockerfile) | `src/implantacao/docker/Dockerfile` |
| F05-E07 | Stack E2E: gateway nginx, api, drogon, raven-sinc, GitHubSimulado, AplicacaoSimulada e serviços `validar-*` | `src/testes/e2e/compose.teste.yml`, `src/testes/e2e/nginx.conf` |
| F05-E08 | Cenários EX e MO-03 no E2E | `src/testes/e2e/execucao.test.mh` |

## Tarefas
- [ ] **F05-T01** Escrever o catálogo:
  - lê `automacoes/*/dracarys.json` e `perfis/*.json` do commit em `refs/dracarys/disponivel`;
  - marca `habilitada` conforme `DROGON_AUTOMACOES_HABILITADAS` e `DROGON_PERFIS_HABILITADOS`;
  - grava tudo e atualiza a linha `catalogo` com o commit e a data;
  - recarrega quando o commit disponível muda. (F05-E01)
- [ ] **F05-T02** Escrever a reserva atômica: um único `UPDATE comando SET status='em_execucao', iniciada_em=coalesce(...) WHERE id IN (SELECT id … status='pendente' AND automacao_id IN (SELECT value FROM json_each(?1)) ORDER BY criada_em LIMIT ?2) RETURNING *`, com o limite em `DROGON_LIMITE_SIMULTANEAS`. Comandos de automações não habilitadas nunca são tocados. (F05-E03)
- [ ] **F05-T03** Escrever a fixação da versão:
  - comando `manual` ou `agendada`: o SHA de `refs/dracarys/disponivel` no momento da reserva;
  - comando `validacao`: `candidatas/<versao_candidata_id>.tar`.

  Sem versão disponível, o comando volta para `pendente` (complemento de MO-05). A materialização em `DRACARYS_DADOS/trabalho/<comando>/fonte` usa `git archive` com `tar`, ou a extração do tar da candidata. `versao_executada` recebe o SHA completo ou o id da candidata. (F05-E02)
- [ ] **F05-T04** Escrever a compatibilidade do perfil:
  - SO por `os.platform()`;
  - arquitetura por `os.arch()` e pelo perfil;
  - runtime instalado por `dotnet --list-runtimes`;
  - SDK por `dotnet --list-sdks`;
  - desktop exigido apenas no Windows com sessão interativa.

  Um perfil incompatível encerra o comando como `falhou`, com `falha.codigo = PERFIL_INCOMPATIVEL` e a mensagem do requisito ausente, sem iniciar a automação (EX-06). (F05-E03)
- [ ] **F05-T05** Escrever a compilação: `dotnet build` (ou `publish`) do projeto do manifesto, fora do timeout da tentativa, limitada por `DROGON_TIMEOUT_COMPILACAO`. Uma falha de compilação vira `falha.codigo = COMPILACAO`. (F05-E03)
- [ ] **F05-T06** Escrever a execução em lote com `cmd.exec_all`, um item por comando reservado. O timeout segue a decisão da Fase 00 (F00-T06): um item que estoura o `timeout:` do `exec_all` derruba o lote inteiro, então o limite da tentativa é aplicado por item. (F05-E03)
  - No Linux, cada item roda `timeout -k <DROGON_TIMEOUT_CARENCIA> <DROGON_TIMEOUT_TENTATIVA> dotnet <dll> --dracarys-parametros <arq> --dracarys-resultado <arq>`. O GNU `timeout` encerra o grupo de processos e sai com 124, ou com 137 quando o processo ignora o SIGTERM e é morto após o `-k`. O GNU `timeout` não aceita `ms`: a duração vai em segundos com fração (`500ms` → `0.5s`); `timeout 500ms` sai com 125 (F00-T06).
  - A saída 124 ou 137 vira `TIMEOUT`.
  - O `timeout:` do `exec_all` é só uma rede de segurança, maior que a tentativa mais a carência. Se ela disparar, todas as tentativas do lote ficam com `TIMEOUT` e seguem a política de repetição.
  - A forma equivalente no Windows fica para a Fase 11.
  - Cada tentativa grava uma linha em `tentativa`.
  - Uma falha com código em `DROGON_FALHAS_REPETIR` volta para uma nova tentativa, até `DROGON_MAX_TENTATIVAS` (a tentativa inicial conta). O status continua não terminal entre as tentativas.
  - O status final é `concluida` ou `falhou`, com `resultado` no formato do OpenAPI e `finalizada_em`.
- [ ] **F05-T07** Escrever a triagem:
  - um código em `DROGON_FALHAS_ABRIR_ISSUE` vira `corrigivel`, marcado para a Fase 07;
  - um código em `DROGON_FALHAS_REPETIR` que esgotou as tentativas vira `transitoria`;
  - os demais viram `sem_acao`.

  A classificação fica em `comando.classificacao_falha`. (F05-E04)
- [ ] **F05-T08** Escrever o loop `drogon.mh`:
  - `on session_start` valida a configuração, aplica o esquema e ativa o WAL;
  - na partida, recupera os comandos `em_execucao` sem processo: a tentativa em aberto vira `interrompida`, e o comando volta para `pendente` se ainda tiver tentativas, ou `falhou` com `INTERROMPIDA`;
  - cada iteração roda catálogo, reserva, execução e triagem dentro de `try`, depois `time.sleep(DROGON_INTERVALO)`;
  - `DRACARYS_MAX_CICLOS` vale para testes;
  - o diretório `trabalho/<comando>` é removido depois de o resultado ser gravado. (F05-E05)
- [ ] **F05-T09** Escrever a primeira versão do Dockerfile, ainda sem empacotamento:
  - estágio de build da API com o SDK 11;
  - estágio final com o runtime ASP.NET Core 11, o SDK de `DRACARYS_DOTNET_SDK_VERSION`, os runtimes de `DRACARYS_DOTNET_RUNTIMES`, git, `coreutils` (`timeout`), `tzdata`, `mhl` 3.0.0 e a extensão SQLite em bundle (de `src/implantacao/extensoes.pin.json`, ao lado do binário do `mhl`);
  - `.dockerignore` excluindo `.mhl/`, `bin/` e `obj/`;
  - usuário não-root.

  A imagem do E2E usa `--platform linux/amd64` para casar com `linux-dotnet8-x64`, ou o perfil `linux-dotnet8-arm64` em execução nativa. (F05-E06)
- [ ] **F05-T10** Escrever o `compose.teste.yml`:
  - `nginx` como gateway externo, fora da imagem;
  - `api`, `drogon`, `raven-sinc`, `githubsimulado` e `aplicacaosimulada`;
  - `validar-drogon` e `validar-raven` com `service_completed_successfully`;
  - volume nomeado para os bancos, o monorepo e o trabalho;
  - variáveis da fixture: limite 1, máximo de 2 tentativas, timeout de 2 s, `repetir: [TIMEOUT, APLICACAO_INDISPONIVEL]` e `abrir_issue: [ELEMENTO_AUSENTE]`.

  O construtor do monorepo roda em um serviço de preparação. (F05-E07)
- [ ] **F05-T11** Escrever os cenários E2E EX-01, EX-05, EX-06, EX-07 (com `lenta-controlada` e as duas datas), EX-08 (`timeout-persistente`), EX-10 (`indisponivel`) e MO-03 (A retido pela barreira enquanto o Raven sincroniza B). Escrever também a parte de reexecução do IN-02: integrar B à `main` do repositório de teste, sincronizar e executar de novo. (F05-E08)
- [ ] **F05-T12** Documentar o head-of-line do lote `exec_all` com limite maior que 1 e fechar na `solucao.md` os pontos "evidências a capturar" e "falhas elegíveis para retentativa", ou deixá-los registrados como decisão provisória.

## Resultado esperado
Pelo gateway, Operações solicita uma execução, o Drogon executa a automação na versão fixada e a API devolve o resultado da mesma execução. O processamento respeita habilitação, perfil, simultaneidade, timeout e tentativas, e a falha recebe uma classificação.

## Critérios de aceite
- **F05-CA01 (EX-01)**
  - Dada `extrair-pedidos` habilitada, com perfil compatível e versão A sincronizada,
  - quando Operações envia `POST /v1/execucoes` pelo nginx e consulta o `Location`,
  - então o comando foi gravado no SQLite, o Drogon executou a automação diretamente e a consulta devolve `status: concluida`, `versao_executada` igual ao SHA de A e os `dados` da fixture.
- **F05-CA02 (EX-05)**
  - Dados comandos pendentes de A (`extrair-pedidos`) e de B (`extrair-pedidos-auditoria`), com só A habilitada,
  - quando o Drogon busca trabalho,
  - então só o comando de A é processado, e o de B continua `pendente`.
- **F05-CA03 (EX-06)**
  - Dado um perfil que exige um runtime ou uma arquitetura ausentes na instância,
  - quando o Drogon verifica o perfil,
  - então a automação não inicia, e o resultado traz `PERFIL_INCOMPATIVEL` com o requisito ausente.
- **F05-CA04 (EX-07)**
  - Dados o limite 1 e dois comandos, o primeiro preso pela barreira de `lenta-controlada`,
  - quando o Drogon processa,
  - então há no máximo uma execução `em_execucao` por vez, a segunda só começa depois da primeira e cada resultado traz os dados da sua data.
- **F05-CA05 (EX-08)**
  - Dados o timeout de 2 s, o máximo de 2 tentativas e `timeout-persistente`,
  - quando a execução roda,
  - então há duas linhas de tentativa com `TIMEOUT`, e o comando termina `falhou` com `tentativas: 2`.
- **F05-CA06 (EX-10)**
  - Dada a aplicação `indisponivel`,
  - quando a execução falha e se esgotam as tentativas,
  - então o resultado traz `APLICACAO_INDISPONIVEL` e `classificacao_falha = transitoria`, e nenhum comando fica marcado para abrir issue.
- **F05-CA07 (MO-03)**
  - Dada uma execução iniciada em A e retida pela barreira, com o remoto recebendo B,
  - quando o Raven sincroniza B e um novo comando é processado,
  - então a execução retida termina com `versao_executada = A`, e a nova usa B.
- **F05-CA08 (IN-02, reexecução)**
  - Dada uma automação que falhava em A,
  - quando B é integrado à `main`, o Raven sincroniza e Operações executa de novo,
  - então a nova execução usa B e conclui, e a execução anterior conserva `versao_executada = A` e o resultado original.
- **F05-CA09**
  - Dado o Drogon encerrado durante uma execução,
  - quando ele reinicia,
  - então o comando órfão é recuperado conforme F05-T08, e nenhum comando fica preso em `em_execucao`.

## Verificação
```sh
mhl lint src/agentes && mhl test src/agentes
docker compose -f src/testes/e2e/compose.teste.yml up -d --build
mhl test src/testes/e2e/execucao.test.mh
```

## Fora do escopo e pendências
- A abertura de issue e a notificação ao Raven ficam na Fase 07.
- O agendamento fica na Fase 06.
- A execução de candidatas fica na Fase 08.
- EX-02 (Windows Forms) fica na Fase 11.
- O IN-02 completo, com o PR integrado, depende da Fase 08.
