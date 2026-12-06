# Fase 06: Agendamento das execuções do Drogon pelo sistema operacional

## Objetivo
Fechar o ponto "mecanismo que insere comandos agendados no banco do Drogon" da `solucao.md`. O agendamento é do sistema operacional, por decisão do usuário:
- no Linux, o `supercronic` roda dentro do contêiner do Drogon e lê um crontab montado por configuração;
- no Windows, o Agendador de Tarefas cumpre o mesmo papel (Fase 11).

Cada linha agendada acorda um ciclo do Drogon com `--input automation=<id>`. O ciclo grava um comando com origem `scheduled` e o executa pelo fluxo normal. Uma chave única por automação e minuto local garante no máximo um comando por disparo, mesmo que o disparo se repita.

## Dependências
- Fase 01: `clock.mh`, com o fuso IANA e o deslocamento de teste.
- Fase 05: o ciclo do Drogon (`drogon.mh`), com a entrada opcional `automation`.

## Cenários cobertos
EX-03 e EX-04.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F06-E01 | Sonda do `supercronic`: fuso, validação, sobreposição, registro e encerramento | `doc/investigacao-agendamento.md`, `specs/fase-06-agendador/sondas/` |
| F06-E02 | Regra pura do disparo agendado: decisão, chave e parâmetros resolvidos | `src/agents/drogon/scheduler.mh` |
| F06-E03 | Integração ao ciclo do Drogon: grava o comando agendado com idempotência por chave | `src/agents/drogon/drogon.mh` |
| F06-E04 | Modelo de crontab do Drogon | `src/deployment/docker/templates/drogon.crontab.template` |
| F06-E05 | Testes MHL da regra pura e cenários E2E | `src/agents/drogon/scheduler.test.mh`, `src/tests/e2e/scheduling.test.mh` |

## Tarefas
- [ ] **F06-T01** Sondar o `supercronic` em contêiner linux-arm64 e linux-amd64, com a versão e o sha256 fixados, e registrar o resultado em `doc/investigacao-agendamento.md`, no formato do relatório da Fase 00:
  - `CRON_TZ=America/Sao_Paulo` com `0 10 * * *`: o próximo disparo registrado é `10:00 -03:00` (13:00Z);
  - `supercronic -test` recusa uma expressão inválida e cita a linha;
  - sobreposição: com um job mais longo que o intervalo, o que acontece sem e com `-overlapping`;
  - o stdout, o stderr e o código de saída de cada job aparecem no log do contêiner;
  - SIGTERM no `supercronic`: espera os jobs em andamento ou os encerra;
  - o ambiente do contêiner chega ao job, inclusive as credenciais, como no `cmd.exec` (F00-T05);
  - dois `mhl run` simultâneos com o mesmo `--state-dir` não se atrapalham; se atrapalharem, cada ciclo usa um diretório próprio.

  Um resultado que contrarie o desenho interrompe a fase e é levado ao usuário. (F06-E01)
- [ ] **F06-T02** Escrever `Scheduler.trigger(request)`, uma regra pura que recebe e devolve objetos tipados. Recebe a automação, os parâmetros (JSON opcional), a hora local do disparo (`Clock.local_time(now_utc, DROGON_TIME_ZONE)`), o agendador habilitado e as automações habilitadas. Devolve uma de três decisões (F06-E02):
  - `record`, com `schedule_key = <automation>@<YYYY-MM-DDTHH:MM>` local e os parâmetros com o marcador `{local_date}` trocado pela data local;
  - `skip_disabled`, quando `DROGON_SCHEDULER_ENABLED=false`;
  - `skip_automation`, quando a automação não está habilitada na instância.
- [ ] **F06-T03** Integrar ao ciclo. Com a entrada `automation`, o ciclo aplica `Scheduler.trigger` antes da reserva. Em `record`, grava o comando `pending` com origem `scheduled`, `schedule_key` e os parâmetros resolvidos, por `INSERT … ON CONFLICT(schedule_key) DO NOTHING`. As decisões `skip_*` só ficam no log. Em seguida, o ciclo segue normalmente e executa o comando. (F06-E03)
- [ ] **F06-T04** Escrever `drogon.crontab.template`, com:
  - `CRON_TZ` igual a `DROGON_TIME_ZONE`;
  - a linha `* * * * *` que acorda o ciclo para os comandos da API;
  - uma linha agendada de exemplo, com `--input automation=extract-orders`;
  - os comentários de formato.

  Documentar em `VARIABLES.md` que o crontab é montado por configuração e que `CRON_TZ` e `DROGON_TIME_ZONE` têm de ser iguais. (F06-E04)
- [ ] **F06-T05** Escrever os testes MHL da regra pura. Os casos (F06-E05):
  - disparo às 10:00 locais;
  - virada de dia (UTC em um dia, local no anterior);
  - dois disparos no mesmo minuto, com a mesma chave;
  - minutos diferentes, com chaves diferentes;
  - agendador desabilitado;
  - automação não habilitada;
  - parâmetros ausentes;
  - marcador `{local_date}`.
- [ ] **F06-T06** Escrever os cenários E2E EX-03 e EX-04 com `DRACARYS_CLOCK_OFFSET` ajustado ao relógio da fixture (`before_trigger` 09:59:59 e `trigger` 10:00:00 em `America/Sao_Paulo`). O teste dispara o ciclo como o crontab faria (`docker compose exec drogon mhl run drogon/drogon.mh …`), e o `supercronic -test` confere o crontab do E2E. (F06-E05)
- [ ] **F06-T07** Registrar a decisão na seção "Decisões de implementação" da `solucao.md` e no `progresso.md`: agendamento pelo sistema operacional, Drogon por ciclos, parâmetros na linha do crontab e disparo perdido com o contêiner parado sem recuperação.

## Resultado esperado
Com o agendador habilitado, cada linha agendada do crontab gera exatamente um comando `scheduled`, no horário do fuso configurado, e ele segue o fluxo normal de execução. Com o agendador desabilitado, o disparo não gera comando, e a execução manual continua funcionando.

## Critérios de aceite
- **F06-CA01 (EX-03)**
  - Dado `extract-orders` habilitada, `DROGON_TIME_ZONE=America/Sao_Paulo` e o relógio em `2026-12-03T09:59:59-03:00`,
  - quando o ciclo de minuto roda (sem `automation`),
  - então nenhum comando agendado existe.
  - Com o relógio em `10:00:00`, o ciclo disparado pela linha agendada grava e executa exatamente um comando com `origin: scheduled` e `schedule_key = extract-orders@2026-12-03T10:00`.
- **F06-CA02 (EX-04)**
  - Dados `DROGON_SCHEDULER_ENABLED=false` e a mesma linha agendada,
  - quando o ciclo agendado roda às 10:00,
  - então zero comandos automáticos são gerados.
  - Uma solicitação manual da mesma automação é executada normalmente.
- **F06-CA03**
  - Dado o mesmo disparo repetido no mesmo minuto,
  - quando os dois ciclos rodam,
  - então existe um único comando para aquela `schedule_key`.
- **F06-CA04**
  - Dado o crontab do modelo com `CRON_TZ=America/Sao_Paulo` e a linha `0 10 * * *`,
  - quando o `supercronic` sobe no contêiner,
  - então o próximo disparo registrado é `10:00 -03:00`, e o `supercronic -test` aceita o arquivo.
- **F06-CA05**
  - Dados os casos de F06-T05,
  - quando se roda `mhl test src/agents/drogon`,
  - então todos passam.

## Verificação
```sh
mhl test src/agents/drogon/scheduler.test.mh
docker compose -f src/tests/e2e/compose.test.yml exec drogon supercronic -test /config/drogon.crontab
mhl test src/tests/e2e/scheduling.test.mh
```

## Fora do escopo e pendências
- Um disparo perdido com o contêiner parado não é recuperado: o cron do sistema operacional não compensa disparos.
- O Agendador de Tarefas do Windows e a tradução do crontab para seus gatilhos ficam na Fase 11 (F11-T01). IN-05 também.
