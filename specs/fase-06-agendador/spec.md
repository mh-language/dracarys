# Fase 06: Agendador de execuções do Drogon

## Objetivo
Implementar a execução por agendamento, que fecha o ponto "mecanismo que insere comandos agendados no banco do Drogon" da `solucao.md`. O próprio loop do Drogon calcula os horários vencidos no fuso configurado e grava comandos com origem `agendada`. Uma chave única por automação, data e horário garante que cada disparo gere no máximo um comando, mesmo depois de um reinício.

## Dependências
- Fase 01: `relogio.mh`, com o fuso IANA e o deslocamento de teste.
- Fase 05: o loop do Drogon.

## Cenários cobertos
EX-03 e EX-04.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F06-E01 | Lógica pura de agenda: interpretação de `DROGON_AGENDA`, disparos vencidos e chave de disparo | `src/agentes/drogon/agendador.mh` |
| F06-E02 | Integração ao loop do Drogon: grava os comandos agendados com idempotência por chave | `src/agentes/drogon/drogon.mh` |
| F06-E03 | Testes MHL da lógica pura e cenários E2E com deslocamento de relógio | `src/agentes/drogon/agendador.test.mh`, `src/testes/e2e/agendamento.test.mh` |

## Tarefas
- [ ] **F06-T01** Definir e documentar em `VARIAVEIS.md` os formatos (F06-E01):
  - `DROGON_AGENDA` = `automacao@HH:MM[|HH:MM]`, com várias entradas separadas por vírgula. Exemplo: `extrair-pedidos@10:00`.
  - `DROGON_AGENDA_PARAMETROS` (opcional) = JSON `{automacao: {parametro: valor}}`, com o marcador `{data_local}` substituído pela data local do disparo.
  - `DROGON_AGENDA_TOLERANCIA` (padrão `15m`) = atraso máximo para disparar um horário perdido.
- [ ] **F06-T02** Escrever `Agendador.disparos_vencidos(agenda, agora_local, ultima_verificacao_local, tolerancia)`, que recebe e devolve objetos tipados. A função é pura: devolve os disparos `{automacao, data, horario, chave}` cujo horário local esteja entre a última verificação e agora, dentro da tolerância. (F06-E01)
- [ ] **F06-T03** Integrar ao loop. A cada iteração, se `DROGON_AGENDADOR_HABILITADO=true`:
  - obter `agora_local` pelo `Relogio.hora_local(agora_utc, DROGON_FUSO)`;
  - gravar cada disparo como comando `pendente`, com origem `agendada`, `agenda_chave` e os parâmetros resolvidos, por `INSERT … ON CONFLICT(agenda_chave) DO NOTHING`.

  Só automações habilitadas na instância geram comandos. (F06-E02)
- [ ] **F06-T04** Escrever os testes MHL: horário exato, um segundo antes, virada de dia, tolerância vencida, duas entradas para a mesma automação, agenda vazia e marcador `{data_local}`. (F06-E03)
- [ ] **F06-T05** Escrever os cenários E2E EX-03 e EX-04 com `DRACARYS_RELOGIO_DESLOCAMENTO` ajustado para o relógio da fixture (`antes_do_disparo` 09:59:59 e `disparo` 10:00:00 em `America/Sao_Paulo`). (F06-E03)
- [ ] **F06-T06** Atualizar a `solucao.md` e o `progresso.md` com a decisão sobre o formato da agenda e a origem dos parâmetros das execuções agendadas. O ponto continua marcado como decisão provisória até o usuário confirmar.

## Resultado esperado
Com o agendador habilitado, cada horário configurado gera exatamente um comando `agendada` no fuso correto, que segue o fluxo normal de execução. Com o agendador desabilitado, nenhum comando automático é gerado, e a execução manual continua funcionando.

## Critérios de aceite
- **F06-CA01 (EX-03)**
  - Dada `extrair-pedidos@10:00` com `DROGON_FUSO=America/Sao_Paulo` e o relógio em `2026-12-03T09:59:59-03:00`,
  - quando o Drogon itera,
  - então nenhum comando agendado existe.
  - Com o relógio em `10:00:00`, exatamente um comando com `origem: agendada` é gravado e executado.
- **F06-CA02 (EX-04)**
  - Dados `DROGON_AGENDADOR_HABILITADO=false` e a mesma agenda,
  - quando o relógio passa pelo horário,
  - então zero comandos automáticos são gerados.
  - Uma solicitação manual da mesma automação é executada normalmente.
- **F06-CA03**
  - Dado o Drogon reiniciado dentro do mesmo minuto do disparo,
  - quando itera de novo,
  - então continua existindo um único comando para aquela `agenda_chave`.
- **F06-CA04**
  - Dado o Drogon parado às 10:00 e iniciado às 10:05, com tolerância de `15m`,
  - quando itera,
  - então o disparo das 10:00 é gerado uma única vez.
  - Iniciado às 10:30, o disparo não é gerado.
- **F06-CA05**
  - Dados os casos de F06-T04,
  - quando se roda `mhl test src/agentes/drogon`,
  - então todos passam.

## Verificação
```sh
mhl test src/agentes/drogon/agendador.test.mh
mhl test src/testes/e2e/agendamento.test.mh
```

## Fora do escopo e pendências
- Expressões cron completas.
- IN-05 (execução gráfica agendada depois de reinício) fica na Fase 11.
