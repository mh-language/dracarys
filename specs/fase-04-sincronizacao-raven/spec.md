# Fase 04: Sincronização do monorepo pelo Three-Eyed Raven

## Objetivo
Implementar o ciclo de sincronização do Three-Eyed Raven: passos 1 a 4 e 6 do "Passo a passo do Three-Eyed Raven" na `solucao.md`. O ciclo:
- clona na primeira vez;
- faz `git fetch` e compara com o remoto;
- faz `git pull` quando há commits novos;
- publica a versão disponível em `refs/dracarys/disponivel` no clone;
- registra cada ciclo, com tentativas e falhas, no SQLite do Raven.

Uma falha preserva a última versão válida.

## Dependências
- Fase 01: `git.mh`, `banco.mh`, `configuracao.mh` e o esquema do Raven.
- Fase 03: o construtor do monorepo e o GitHubSimulado com git por HTTP e falhas injetáveis.

## Cenários cobertos
MO-01, MO-02, MO-04 (as duas variantes), MO-05 e MO-06. O MO-03 fecha na Fase 05, junto com o Drogon.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F04-E01 | Ferramentas de sincronização: estado da cópia, clone, comparação, atualização, publicação da versão e classificação de falha | `src/agentes/raven/sinc.mh` |
| F04-E02 | Loop de sincronização (daemon) | `src/agentes/raven/sincronizacao.mh` |
| F04-E03 | Testes MHL das ferramentas e testes de processo do loop | `src/agentes/raven/*.test.mh` |
| F04-E04 | Cenários MO no E2E | `src/testes/e2e/sincronizacao.test.mh` |

## Tarefas
- [ ] **F04-T01** Escrever `Sinc.estado_copia(dir)`, que devolve `ausente`, `valida` ou `corrompida` (o diretório existe sem `.git`), e `Sinc.versao_disponivel(dir)`, que lê `refs/dracarys/disponivel` ou devolve `null`. (F04-E01)
- [ ] **F04-T02** Escrever `Sinc.sincronizar(cfg)`, que roda as tentativas com até `RAVEN_MAX_TENTATIVAS` (a tentativa inicial conta), cada uma limitada por `RAVEN_TIMEOUT_TENTATIVA`. (F04-E01)
  - Sem cópia: `clone --branch RAVEN_BRANCH`.
  - Com cópia: `fetch`, depois comparação de `HEAD` com `origin/<branch>`; se houver diferença, `pull --ff-only`.
  - Em caso de sucesso: `update-ref refs/dracarys/disponivel <sha>`.
  - A falha registra a operação (`clone`, `fetch` ou `pull`) e o erro. Só se repete quando a classificação está em `RAVEN_FALHAS_REPETIR` (padrão `GIT_TRANSITORIO`).
- [ ] **F04-T03** Registrar no SQLite do Raven:
  - o início do ciclo;
  - cada tentativa;
  - a conclusão, com o commit disponível;
  - a falha, com a operação e o erro.

  Na primeira sincronização que falha, a linha do ciclo registra "monorepo indisponível para execução". (F04-E01)
- [ ] **F04-T04** Escrever `sincronizacao.mh` como `loop workflow`:
  - `on session_start` valida a configuração e aplica o esquema;
  - cada iteração roda `Sinc.sincronizar` dentro de `try` e espera `RAVEN_INTERVALO` com `time.sleep`;
  - `DRACARYS_MAX_CICLOS` encerra com `break`, só para testes;
  - uma falha de iteração nunca derruba o processo.

  O processo inicia com `--state-dir` próprio e `--env-file` vazio. (F04-E02)
- [ ] **F04-T05** Escrever os testes MHL contra repositórios bare locais, cobrindo clone, sem mudança, atualizado, falha de fetch e de pull com um remoto inválido ou removido e a classificação de stderr. (F04-E03)
- [ ] **F04-T06** Escrever os cenários E2E MO-01, MO-02, MO-04 (fetch e pull), MO-05 e MO-06, com o GitHubSimulado e a injeção de falhas da fixture. (F04-E04)
- [ ] **F04-T07** Documentar o gatilho de sincronização como intervalo, a decisão sobre `RAVEN_FUSO` (reservado para uma agenda futura) e o mecanismo de estabilidade da versão (refs mais materialização pelo Drogon), fechando os pontos "em aberto" na `solucao.md`.

## Resultado esperado
O Raven mantém uma cópia local sincronizada com a branch configurada. Novas execuções sempre encontram a versão válida mais recente em `refs/dracarys/disponivel`. Falhas ficam registradas e nunca apagam a versão anterior.

## Critérios de aceite
- **F04-CA01 (MO-01)**
  - Dada a instalação sem cópia local e o remoto em A (`clone-sucesso`),
  - quando ocorre a primeira sincronização,
  - então a cópia contém A, `refs/dracarys/disponivel` aponta para A e o ciclo fica `concluida` no SQLite.
- **F04-CA02 (MO-02)**
  - Dados o local em A e o remoto em A (`remoto-sem-mudanca`),
  - quando o ciclo roda,
  - então termina com A disponível e nenhum `pull` é executado.
- **F04-CA03 (MO-04, fetch)**
  - Dados o local em A, o remoto em B e `fetch` falhando com `GIT_TRANSITORIO` nas duas tentativas,
  - quando o ciclo roda,
  - então o erro fica registrado com a operação `fetch` e duas tentativas, e A continua disponível.
- **F04-CA04 (MO-04, pull)**
  - Dado o `pull` falhando nas duas tentativas depois de o `fetch` localizar B,
  - quando o ciclo roda,
  - então o erro fica registrado com a operação `pull`, e A continua disponível.
- **F04-CA05 (MO-05)**
  - Dada a instalação sem cópia e o `clone` falhando nas duas tentativas,
  - quando o ciclo roda,
  - então o erro fica registrado, `refs/dracarys/disponivel` não existe e o ciclo indica o monorepo indisponível.
- **F04-CA06 (MO-06)**
  - Dados o local em A e o remoto em B, com o primeiro `fetch` falhando com `GIT_TRANSITORIO`,
  - quando a segunda tentativa conclui,
  - então B fica disponível depois de duas tentativas, e o ciclo termina.
- **F04-CA07**
  - Dada uma exceção inesperada em uma iteração, como um diretório sem permissão,
  - quando o loop continua,
  - então a iteração seguinte roda normalmente e o processo não termina.
- **F04-CA08**
  - Dado `DRACARYS_MAX_CICLOS=2`,
  - quando se roda `mhl run src/agentes/raven/sincronizacao.mh`,
  - então o processo encerra com código 0 depois de dois ciclos registrados.

## Verificação
```sh
mhl lint src/agentes && mhl test src/agentes/raven
docker compose -f src/testes/e2e/compose.teste.yml up -d --build githubsimulado
mhl test src/testes/e2e/sincronizacao.test.mh
```

## Fora do escopo e pendências
- A sincronização das releases de migração (passo 5) fica na Fase 09.
- As notificações recebidas pelo Raven ficam nas Fases 07 e 08.
