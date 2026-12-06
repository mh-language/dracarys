# Fase 00: Testes iniciais do MHL 3.0.0

## Objetivo
Confirmar no runtime **MHL 3.0.0** os comportamentos que o desenho do [plano](../plano.md) pressupõe e que as skills deixam ambíguos. Cada teste responde a uma pergunta e termina com a evidência e a consequência para o desenho. Quando um resultado contraria o desenho, o trabalho para: a decisão é registrada em [`progresso.md`](../progresso.md) e trazida ao usuário antes da Fase 01.

## Dependências
Nenhuma. Esta é a primeira fase.

## Cenários cobertos
Nenhum cenário de `doc/cenarios-de-teste.md` diretamente. A fase sustenta as premissas de todas as demais.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F00-E01 | Programas de teste (`.mh`) e scripts de apoio, reproduzíveis | `specs/fase-00-testes-iniciais-mhl/sondas/` |
| F00-E02 | Relatório dos testes: pergunta, programa, comando, saída observada e consequência de cada um | `doc/investigacao-mhl-3.md` |
| F00-E03 | Solicitação aos mantenedores para cada limitação confirmada, no formato da `solucao.md` | `doc/solicitacoes-mhl/<tema>.md` |
| F00-E04 | Ajustes no plano e nos specs das fases afetadas, quando um teste contrariar o desenho | `specs/plano.md`, `specs/fase-XX-*/spec.md` |

## Tarefas
- [x] **F00-T01** Registrar o ambiente no relatório: `mhl version` (deve ser `mhl 3.0.0`), o SO e a arquitetura, a versão do git e do Docker. (F00-E02)
- [x] **F00-T02** **Partida e `fail`.** Um workflow `loop` com `on session_start` que chama `fail("…")` quando falta uma variável. Medir o código de saída, em que stream sai a mensagem (stdout ou stderr) e se algum step rodou. Medir se o hook dispara uma vez por execução ou uma vez por iteração, e se dispara de novo com `--resume`. (F00-E01)
- [x] **F00-T03** **`env()` e `.env`.**
  - O `env()` distingue variável definida vazia de variável ausente?
  - O `mhl run` carrega `./.env` por padrão? Como desligar isso no Linux (`--env-file /dev/null`) e no Windows (`NUL` ou um arquivo vazio)?
  - O `--env-file` com caminho inexistente falha?
- [x] **F00-T04** **Checkpoint.**
  - O que de `var`, `const`, `mem` e entradas vai para `.mhl/state` e se fica em claro.
  - O tamanho do estado depois de 1000 iterações de um `loop workflow`.
  - O comportamento com SIGTERM no meio de um step.
  - O efeito de `--state-dir`.
- [x] **F00-T05** **`cmd.exec` com `timeout:` vindo de `env()`** (por exemplo `"2s"`):
  - Ao estourar, ele lança erro ou devolve um valor? Qual a mensagem?
  - Mata a árvore de processos? Testar com `sh -c "sleep 30 & sleep 30"` e conferir os processos órfãos.
  - O processo filho herda as variáveis de ambiente do `mhl`?
  - Qual o limite de stdout capturado?
  - O `cwd:` funciona?
- [x] **F00-T06** **`cmd.exec_all`.** O timeout vale por comando ou para o lote? A ordem dos resultados é a de entrada? Há limite de paralelismo?
- [x] **F00-T07** **Timeout de step.** Um `step X timeout <expressão>` aceita valor vindo de `env()`? Se não aceitar, registrar o literal recomendado como teto.
- [x] **F00-T08** **SQLite 1.0.0.**
  - Instalar pela URL com sha256 (`mhl extension install '…/packages-v1.1.0/mhl-sql-sqlite.tar.gz#sha256=32c4499b5b8a127e124294ed40d8e51f34b4ecbd39f95d5846e72ed51d576fa4'`) e, se não houver rede, pelo arquivo local em `~/dev/mhl-lang/src/mhl-packages/dist/release/`. O teste mostrou que esse hash era o de um build local; o da release publicada é `6ed87fc2…`.
  - Gerar o bundle com `mhl extension bundle` para `linux/arm64`, `linux/amd64` e `windows/amd64`.
  - Os argumentos são variádicos (`Db.query(sql, a, b)`) ou array (`Db.query(sql, [a, b])`)?
  - Funcionam `UPDATE … RETURNING` por `query` e `PRAGMA journal_mode=WAL` por `query`?
  - A coluna declarada `JSON` volta como objeto?
  - Lista por `json_each(?1)`.
- [x] **F00-T09** **Concorrência no SQLite.** Dois processos `mhl` e um programa .NET com `Microsoft.Data.Sqlite` gravam no mesmo arquivo em WAL. Conferir que não há `SQLITE_BUSY` com `busy_timeout_ms` padrão e que a reserva por `UPDATE … RETURNING` nunca entrega o mesmo item a dois processos (100 itens, dois consumidores).
- [x] **F00-T10** **`mhl serve a2a`.**
  - Servir um workflow tipado com `--token`.
  - Chamar `message/send` por `http.post` com `params.message.metadata.skill` e `metadata.input`, depois consultar `tasks/get`, e registrar o envelope exato de pedido e resposta.
  - Conferir a recusa sem token ou com token errado.
  - Medir duas chamadas simultâneas (são concorrentes?) e o efeito de `--max-concurrent-runs`, se existir no `serve a2a`.
  - Servir um workflow que usa a extensão SQLite.
  - Conferir o `context.principal` com `--principal-header`, para confirmar ou não a limitação de `doc/comunicacao-a2a.md`.
- [x] **F00-T11** **git com repositório bare local.**
  - Duas criações simultâneas da mesma ref com `git push --force-with-lease=<ref>: origin <sha>:<ref>`, repetidas 20 vezes.
  - Compare-and-swap com `--force-with-lease=<ref>:<sha-antigo>`.
  - `git commit-tree` da árvore vazia com uma mensagem JSON.
  - Push de refs fora de `refs/heads` e `refs/tags`.
  - `git archive --format=tar -o x.tar <sha>` seguido de `tar -xf`.
  - Repetir o essencial por HTTP com `git http-backend`.
- [x] **F00-T12** **`http.*`.**
  - `.json` em resposta `application/problem+json`.
  - Maiúsculas e minúsculas no nome dos cabeçalhos da resposta (`Location`).
  - `timeout:` vindo de `env()`.
  - Erro de transporte, que lança, contra status não-2xx, que volta como valor.
- [x] **F00-T13** **Agentes de IA.**
  - Um `agent` com `command: env("…")`, `cwd` vindo de input e `timeout:` vindo de env.
  - `claude -p` em um contêiner Linux, como usuário não-root, com `--permission-mode acceptEdits`, editando um arquivo no `cwd`. Usar credencial de teste ou só conferir que inicia e pede autenticação.
  - Registrar os argumentos não interativos equivalentes de `codex exec` e `copilot -p`.
- [x] **F00-T14** **Fuso horário.** Confirmar que `time.*` não converte para fuso IANA. Medir a alternativa: `TZ=America/Sao_Paulo date` (GNU no contêiner e BSD no macOS) e `pwsh` com `TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")`. Converter `2026-12-03T13:00:00Z` para a hora local e conferir `10:00`.
- [x] **F00-T15** Consolidar o relatório `doc/investigacao-mhl-3.md`. Cada item tem a pergunta, o programa mínimo, o comando, a saída observada e a consequência para o desenho: "confirma o plano" ou "muda X na fase Y". (F00-E02)
- [x] **F00-T16** Escrever as solicitações aos mantenedores para as limitações confirmadas. Fuso horário é esperado; `context.principal` vazio entra se confirmado. Cada uma traz a versão testada, os passos, o comportamento observado e o esperado e os critérios de aceite. (F00-E03)
- [x] **F00-T17** Propagar as mudanças de desenho aos specs afetados e registrar cada decisão em `progresso.md`, em "Bloqueios e decisões". (F00-E04)

## Resultado esperado
Cada premissa do desenho fica marcada como **confirmada** ou **refutada**, com evidência reproduzível. O plano segue sem ajustes, ou os ajustes estão listados, aprovados pelo usuário e refletidos nos specs das fases.

## Critérios de aceite
- **F00-CA01**
  - Dado o relatório `doc/investigacao-mhl-3.md`,
  - quando se confere cada tarefa de F00-T02 a F00-T14,
  - então cada uma tem pergunta, comando reproduzível, saída observada e consequência para o desenho.
- **F00-CA02**
  - Dado qualquer teste em `sondas/`,
  - quando executado com o comando registrado no relatório,
  - então roda com `mhl 3.0.0` e reproduz a saída registrada.
- **F00-CA03**
  - Dadas 20 rodadas de duas criações simultâneas da mesma ref em um repositório bare,
  - quando os dois pushes correm juntos,
  - então exatamente um vence em todas as rodadas.
- **F00-CA04**
  - Dados 100 comandos pendentes no SQLite e dois consumidores concorrentes,
  - quando ambos reservam com `UPDATE … RETURNING`,
  - então cada comando é entregue exatamente uma vez.
- **F00-CA05**
  - Dado um envelope `message/send` com `metadata.skill` e `metadata.input`,
  - quando enviado a `mhl serve a2a --token` com o token certo e com o errado,
  - então o certo conclui a tarefa, consultável por `tasks/get`, e o errado é recusado.
- **F00-CA06**
  - Dada uma premissa refutada,
  - quando se confere `progresso.md` e os specs,
  - então há uma decisão registrada, aprovada pelo usuário, e os specs afetados estão atualizados.
- **F00-CA07**
  - Dada a limitação de fuso horário,
  - quando se lê `doc/solicitacoes-mhl/resolvidas/fuso-horario.md`,
  - então ela segue o formato da seção "Limitações do MHL" da `solucao.md`.

## Verificação
```sh
mhl version                                   # mhl 3.0.0
cd specs/fase-00-testes-iniciais-mhl/sondas
for f in */*.mh */servidor/*.mh; do echo "== $f"; mhl lint "$f"; done
```
Todos imprimem `No problems found.`, menos `t07-timeout-step/expressao.mh`, que falha de propósito: é o teste do erro de parse.
Cada teste tem um diretório `tNN-*` em `sondas/`. O comando de execução de cada um, com as variáveis `SONDA_*`, o bundle da extensão SQLite e os servidores de apoio, está na seção do teste em `doc/investigacao-mhl-3.md`.

## Fora do escopo e pendências
- Nenhum código de produção em `src/`.
- O teste no Windows nativo (`--env-file NUL`, extensões no Windows) fica registrado como pendente, para homologação na Fase 11.
