# Fase 06: Agendamento das execuções do Drogon (removida)

**Situação:** removida em 2026-12-06, por decisão do usuário, antes de qualquer tarefa ser iniciada.

## Decisão
O Dracarys deixa de agendar execuções. Ele executa só o que chega pela API: os pedidos de `POST /v1/executions` e as validações. Quem precisa de uma execução num horário usa um agendador externo que chama a API pelo gateway, como o cron no Linux ou o Agendador de Tarefas do Windows. Isso fica documentado como orientação, sem código do Dracarys: item "Sem agendamento" das "Decisões de implementação" da `solucao.md` e `INSTALL.md` da Fase 10 (F10-T06).

A decisão substitui:
- a decisão "Agendamento" de 2026-12-05, que punha o agendamento no sistema operacional;
- a parte "o disparo que só enfileira" da decisão "Drogon contínuo", de 2026-12-06.

## O que a fase previa e não será feito
- a sonda do `supercronic` (F06-T01);
- a regra pura `Scheduler.trigger` em `drogon/lib/scheduler.mh` (F06-T02);
- o disparo `drogon/enqueue.mh`, com a origem `scheduled` e a chave `schedule_key` (F06-T03);
- o modelo `drogon.crontab.template` e o serviço `drogon-scheduler` (F06-T04);
- os testes da regra e o E2E `scheduling.test.mh` (F06-T05 e F06-T06);
- o registro da decisão (F06-T07), substituído pelo item "Sem agendamento".

## Efeitos nas outras partes
- **Cenários:** EX-03 e EX-04 ficam marcados como removidos em `doc/cenarios-de-teste.md`, e os IDs não são reaproveitados. O IN-05 passa a ser uma execução pedida pela API depois da reinicialização (Fase 11).
- **Contrato:** sai a origem `scheduled` da API e do banco do Drogon, com a coluna `schedule_key`, a restrição `command_schedule` e o índice `command_schedule_key`.
- **Variáveis:** saem `DROGON_SCHEDULER_ENABLED` e `DROGON_TIME_ZONE`.
- **Implantação:** saem o `supercronic` da imagem, o serviço `drogon-scheduler` do compose (Fase 10) e, no Windows, a tarefa por linha agendada (Fase 11).
- **Contagem:** as 7 tarefas (F06-T01 a F06-T07) e os 5 critérios de aceite (F06-CA01 a F06-CA05) saem do total do `progresso.md`. Os IDs `F06-*` não são reaproveitados.
- **Nomes:** os nomes do agendamento ficam marcados como removidos em `doc/glossario.md`.
