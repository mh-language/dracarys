# Fase 04: Sincronização do monorepo pelo Three-Eyed Raven

## Objetivo
Implementar o ciclo de sincronização do Three-Eyed Raven: passos 1 a 4 e 6 do "Passo a passo do Three-Eyed Raven" na `solucao.md`. O ciclo:
- clona na primeira vez;
- faz `git fetch` e compara com o remoto;
- faz `git pull` quando há commits novos;
- publica a versão disponível em `refs/dracarys/available` no clone;
- registra cada ciclo, com tentativas e falhas, no SQLite do Raven.

Uma falha preserva a última versão válida.

## Dependências
- Fase 01: `git.mh`, `db.mh`, `config.mh` e o esquema do Raven.
- Fase 03: o construtor do monorepo e o FakeGitHub com git por HTTP e falhas injetáveis.

## Cenários cobertos
MO-01, MO-02, MO-04 (as duas variantes), MO-05 e MO-06. O MO-03 fecha na Fase 05, junto com o Drogon.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F04-E01 | Ferramentas de sincronização: estado da cópia, clone, comparação, atualização, publicação da versão e classificação de falha | `src/agents/raven/lib/sync-tools.mh` |
| F04-E02 | Loop de sincronização (daemon) | `src/agents/raven/sync.mh` |
| F04-E03 | Testes MHL das ferramentas e testes de processo do loop | `src/agents/raven/tests/*.test.mh` |
| F04-E04 | Cenários MO no E2E | `src/tests/e2e/sync.test.mh` |

## Tarefas
- [x] **F04-T01** Escrever `Sync.copy_state(dir)`, que devolve `missing`, `valid` ou `corrupt` (o diretório existe sem `.git`), e `Sync.available_version(dir)`, que lê `refs/dracarys/available` ou devolve `null`. (F04-E01)
- [x] **F04-T02** Escrever `Sync.synchronize(cfg)`, que roda as tentativas com até `RAVEN_MAX_ATTEMPTS` (a tentativa inicial conta), cada uma limitada por `RAVEN_ATTEMPT_TIMEOUT`. O método não se chama `run`: no MHL 3.1.0, uma tool com método `run` fica indefinida na execução, sem aviso do lint. (F04-E01)
  - Uma tentativa nova repete só a operação que falhou (`clone`, `fetch` ou `pull`), não o ciclo inteiro. Assim, em `pull-failure`, o `fetch` conclui uma vez e o `pull` falha nas duas tentativas.
  - Antes do primeiro clone, a validação recusa uma `DRACARYS_MONOREPO_URL` com credencial embutida (`https://usuario:token@host/…`), que levaria o token ao argv e às mensagens do git. O ajuste é no tipo `Url` de `common/config.mh`, com teste (recomendação da auditoria da Fase 01).
  - Sem cópia: `clone --branch RAVEN_BRANCH`.
  - Com cópia: `fetch`, depois comparação de `HEAD` com `origin/<branch>`; se houver diferença, `pull --ff-only`.
  - Em caso de sucesso: `update-ref refs/dracarys/available <sha>`.
  - A falha registra a operação (`clone`, `fetch` ou `pull`) e o erro. Só se repete quando a classificação está em `RAVEN_RETRY_FAILURES` (padrão `GIT_TRANSIENT`).
- [x] **F04-T03** Registrar no SQLite do Raven:
  - o início do ciclo;
  - cada tentativa;
  - a conclusão, com o commit disponível;
  - a falha, com a operação e o erro.

  Na primeira sincronização que falha, a linha do ciclo registra "monorepo indisponível para execução". (F04-E01)
- [x] **F04-T04** Escrever `sync.mh` como `loop workflow`:
  - `on session_start` valida a configuração e aplica o esquema;
  - cada iteração roda `Sync.synchronize` dentro de `try` e espera `RAVEN_INTERVAL` com `time.sleep`;
  - `DRACARYS_MAX_CYCLES` encerra com `break`, só para testes;
  - uma falha de iteração nunca derruba o processo.

  O processo inicia com `--state-dir` próprio e `--env-file` vazio. (F04-E02)
- [x] **F04-T05** Escrever os testes MHL contra repositórios bare locais, cobrindo clone, sem mudança, atualizado, falha de fetch e de pull com um remoto inválido ou removido e a classificação de stderr. (F04-E03)
- [x] **F04-T06** Escrever os cenários E2E MO-01, MO-02, MO-04 (fetch e pull), MO-05 e MO-06, com o FakeGitHub e a injeção de falhas da fixture. (F04-E04)
  - Esta fase cria a primeira versão de `src/tests/e2e/compose.test.yml`, só com o `fake-github`; a F05-T10 a completa.
  - O Raven roda no host, com `mhl run`, porque a imagem do Dracarys só chega na Fase 05.
  - Em `pull-failure`, a falha usa `skip: 1`: o FakeGitHub deixa passar o `fetch` e falha os dois `pull` seguintes.
- [x] **F04-T07** Documentar o gatilho de sincronização como intervalo, a decisão sobre `RAVEN_TIME_ZONE` (reservado para uma agenda futura) e o mecanismo de estabilidade da versão (refs mais materialização pelo Drogon), fechando os pontos "em aberto" na `solucao.md`.

## Resultado esperado
O Raven mantém uma cópia local sincronizada com a branch configurada. Novas execuções sempre encontram a versão válida mais recente em `refs/dracarys/available`. Falhas ficam registradas e nunca apagam a versão anterior.

## Critérios de aceite
- **F04-CA01 (MO-01)**
  - Dada a instalação sem cópia local e o remoto em A (`clone-success`),
  - quando ocorre a primeira sincronização,
  - então a cópia contém A, `refs/dracarys/available` aponta para A e o ciclo fica `succeeded` no SQLite.
- **F04-CA02 (MO-02)**
  - Dados o local em A e o remoto em A (`remote-unchanged`),
  - quando o ciclo roda,
  - então termina com A disponível e nenhum `pull` é executado.
- **F04-CA03 (MO-04, fetch)**
  - Dados o local em A, o remoto em B e `fetch` falhando com `GIT_TRANSIENT` nas duas tentativas,
  - quando o ciclo roda,
  - então o erro fica registrado com a operação `fetch` e duas tentativas, e A continua disponível.
- **F04-CA04 (MO-04, pull)**
  - Dado o `pull` falhando nas duas tentativas depois de o `fetch` localizar B,
  - quando o ciclo roda,
  - então o erro fica registrado com a operação `pull`, e A continua disponível.
- **F04-CA05 (MO-05)**
  - Dada a instalação sem cópia e o `clone` falhando nas duas tentativas,
  - quando o ciclo roda,
  - então o erro fica registrado, `refs/dracarys/available` não existe e o ciclo indica o monorepo indisponível.
- **F04-CA06 (MO-06)**
  - Dados o local em A e o remoto em B, com o primeiro `fetch` falhando com `GIT_TRANSIENT`,
  - quando a segunda tentativa conclui,
  - então B fica disponível depois de duas tentativas, e o ciclo termina.
- **F04-CA07**
  - Dada uma exceção inesperada em uma iteração, como um diretório sem permissão,
  - quando o loop continua,
  - então a iteração seguinte roda normalmente e o processo não termina.
- **F04-CA08**
  - Dado `DRACARYS_MAX_CYCLES=2`,
  - quando se roda `mhl run src/agents/raven/sync.mh`,
  - então o processo encerra com código 0 depois de dois ciclos registrados.

## Verificação
```sh
mhl lint src/agents && mhl test src/agents/raven
docker compose -f src/tests/e2e/compose.test.yml up -d --build fake-github
mhl test src/tests/e2e/sync.test.mh
```

## Fora do escopo e pendências
- A sincronização das releases de migração (passo 5) ficava na Fase 09 e saiu em 2026-12-06: a migração passou a ser entregue por pull request.
- As notificações recebidas pelo Raven ficam nas Fases 07 e 08.
