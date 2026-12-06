# Progresso da implementação do Dracarys

> **Regra:** registre aqui **cada avanço**: tarefa concluída, critério de aceite verificado, bloqueio ou decisão. A cada avanço:
> 1. Atualize a linha da fase no **Resumo por fase** (situação, contagens e data).
> 2. Acrescente uma linha no fim do **Registro de avanços**, citando o ID (`Fxx-Tyy`, `Fxx-CAyy` ou `Fxx-Eyy`) e a evidência: o comando executado, o teste ou o arquivo.
> 3. Se houver bloqueio ou decisão, registre-o em **Bloqueios e decisões**.
>
> Marque também a tarefa como `[x]` no `spec.md` da fase. Um critério de aceite só conta como atendido com evidência reproduzível.

Plano mestre: [`plano.md`](plano.md). Situações possíveis: `não iniciada`, `em andamento`, `concluída`, `bloqueada` e `pendente de host externo`.

## Resumo por fase

| Fase | Spec | Situação | Tarefas | Critérios de aceite | Último avanço |
|---|---|---|---|---|---|
| 00 Testes iniciais do MHL 3.0.0 | [spec](fase-00-testes-iniciais-mhl/spec.md) | concluída | 17/17 | 7/7 | 2026-12-05 |
| 01 Fundação | [spec](fase-01-fundacao/spec.md) | não iniciada | 0/12 | 0/10 | — |
| 02 API | [spec](fase-02-api/spec.md) | não iniciada | 0/11 | 0/11 | — |
| 03 Dublês de teste | [spec](fase-03-dubles-de-teste/spec.md) | não iniciada | 0/12 | 0/11 | — |
| 04 Sincronização no Raven | [spec](fase-04-sincronizacao-raven/spec.md) | não iniciada | 0/7 | 0/8 | — |
| 05 Execução no Drogon | [spec](fase-05-execucao-drogon/spec.md) | não iniciada | 0/12 | 0/9 | — |
| 06 Agendador | [spec](fase-06-agendador/spec.md) | não iniciada | 0/6 | 0/5 | — |
| 07 Issues e A2A | [spec](fase-07-issues-e-a2a/spec.md) | não iniciada | 0/10 | 0/6 | — |
| 08 Gendry | [spec](fase-08-gendry/spec.md) | não iniciada | 0/10 | 0/13 | — |
| 09 Samwell e releases | [spec](fase-09-samwell/spec.md) | não iniciada | 0/12 | 0/6 | — |
| 10 Empacotamento Linux | [spec](fase-10-empacotamento-linux/spec.md) | não iniciada | 0/8 | 0/6 | — |
| 11 Windows | [spec](fase-11-windows/spec.md) | não iniciada | 0/8 | 0/6 | — |
| **Total** | | | **17/125** | **7/98** | |

## Cobertura dos cenários de teste

| Cenário | Fase | Situação |
|---|---|---|
| EX-01, EX-05, EX-06, EX-07, EX-08, EX-10 | 05 | não iniciado |
| EX-02 | 11 | pendente de host Windows |
| EX-03, EX-04 | 06 | não iniciado |
| EX-09 | 07 | não iniciado |
| MO-01, MO-02, MO-04, MO-05, MO-06 | 04 | não iniciado |
| MO-03 | 05 | não iniciado |
| MO-07, MO-08 | 08 | não iniciado |
| CO-01 a CO-10 | 08 | não iniciado |
| MI-01, MI-04, MI-05, MI-07 | 09 | não iniciado |
| MI-02 (consumo da release) | 09 | não iniciado |
| MI-02 (conversão validada), MI-03, MI-06 | 11 | pendente de host Windows |
| IN-01 | 08 | não iniciado |
| IN-02 | 05 (reexecução) e 08 (correção integrada) | não iniciado |
| IN-03 Linux local | 10 | não iniciado |
| IN-03 Windows e EC2 | 11 | pendente de host externo |
| IN-04 | 01 | não iniciado |
| IN-05 | 11 | pendente de host Windows |
| IN-06 | — | pendente de tokens reais do GitHub |
| IN-07, IN-08 | 10 | não iniciado |

## Registro de avanços

| Data | Fase | ID | Avanço | Evidência |
|---|---|---|---|---|
| 2026-12-05 | — | — | Plano mestre e specs das fases 00 a 11 criados. Repositório iniciado (`git init -b main`), com `AGENTS.md`, `CLAUDE.md`, subagentes em `.claude/agents/` e skills do MHL 3.0.0 em `.claude/skills/`. Links da `solucao.md` corrigidos para `.claude/skills`. | `specs/`, `.claude/`, `git status` |
| 2026-12-05 | 00 | F00-T01 | Ambiente registrado: mhl 3.0.0, macOS 26.6.2 arm64, git 2.51.1, Docker 29.9.3 (servidor linux/aarch64), SDKs .NET 9/10/11, sem `pwsh`. | `doc/investigacao-mhl-3.md`, seção Ambiente |
| 2026-12-05 | 00 | F00-T02 | `fail` no `on session_start` sai com código 1, mensagem em stderr, nenhum step roda e nada é gravado. O hook dispara uma vez por execução do loop e de novo no `--resume`. Confirma o plano. | `sondas/t02-partida/`: `mhl run partida.mh --env-file /dev/null` e `mhl run resume.mh [--resume]` |
| 2026-12-05 | 00 | F00-T03 | `env()` devolve `""` para vazia e ausente. `./.env` é carregado por padrão; processo vence o `.env`; `--env-file /dev/null` ou arquivo vazio desligam; arquivo inexistente sai com 1. Confirma o plano. | `sondas/t03-env/env.mh` com `--env-file /dev/null`, `vazio.env` e `nao-existe.env` |
| 2026-12-05 | 00 | F00-T04 | Checkpoint: `var`, `const`, `mem` e entradas em claro (0644), locais de `tool` fora. Loop grava só `mem` (~360 bytes, constante em 1000 iterações). SIGTERM/SIGINT cancelam o step, matam a árvore do `cmd`, saem com 1 e não rodam `session_end`. `--resume` sem checkpoint começa do zero sem aviso. Confirma o plano. | `sondas/t04-checkpoint/`: `conteudo.mh`, `crescimento.mh`, `sinal.mh` + `kill -TERM` |
| 2026-12-05 | 00 | F00-T05 | `cmd.exec`: timeout de env aplicado; ao estourar lança e mata a árvore; saída ≠ 0 é valor; filho herda todo o ambiente, inclusive o `--env-file`; stdout sem limite (200 MB). Muda o desenho: o wrapper limita a saída guardada; a herança das credenciais foi aceita como risco (ver Bloqueios e decisões). | `sondas/t05-cmd/cmd.mh` com `herdada.env`, `SONDA_TIMEOUT=abc`, `SONDA_BYTES=200000000` |
| 2026-12-05 | 00 | F00-T06 | `exec_all`: ordem de entrada, sem limite de paralelismo (200×1s em ~2s), mas um timeout faz o lote inteiro lançar e perde os demais resultados. Muda o desenho da Fase 05: timeout da tentativa por `timeout -k` (saída 124). | `sondas/t06-exec-all/exec-all.mh`; `docker run debian:bookworm-slim … timeout -k 1s 2s …` → 124 |
| 2026-12-05 | 00 | F00-T07 | `step … timeout` só aceita literal (erro de parse com `env()`); ao estourar falha o step e sai com 1. Confirma o plano: daemons sem timeout de step. | `sondas/t07-timeout-step/`: `mhl lint expressao.mh`, `mhl run literal.mh` |
| 2026-12-05 | 00 | F00-T08 | SQLite 1.0.0: o sha256 do plano era de um build local; o da release publicada é `6ed87fc2…`. Argumentos variádicos; WAL e `RETURNING` por `query`; `JSON` volta como objeto; `json_each(?1)` aceita array; `execScript` atômico; funciona sob `mhl test`. Bundle gerado para linux/arm64, linux/amd64 e windows/amd64 e carregado num contêiner Debian não-root. O lock vendorizado no macOS sombreia o bundle e quebra no Linux. Muda o desenho das Fases 01 e 10. | `sondas/t08-sqlite/`: `sqlite.mh`, `teste.mh`, `pin.json`; `mhl extension bundle`; `docker run debian:bookworm-slim … mhl run sqlite.mh` |
| 2026-12-05 | 00 | F00-T09 | Dois consumidores `mhl` e um .NET (`Microsoft.Data.Sqlite`) no mesmo banco WAL: nenhum `SQLITE_BUSY`, cada item entregue exatamente uma vez (100 e 1000 itens; 10/10 rodadas de 100). Confirma o plano. | `sondas/t09-concorrencia/rodar.mh` com `SONDA_ITENS=100` e `1000` |
| 2026-12-05 | 00 | F00-CA04 | Atendido: 100 itens, consumidores concorrentes com `UPDATE … RETURNING`, cada item entregue exatamente uma vez, em 10 de 10 rodadas. | `sondas/t09-concorrencia/rodar.mh` (falha se `entregas`, `distintos` ou `divergentes` não baterem) |
| 2026-12-05 | 00 | F00-T10 | `serve a2a`: envelope confirmado (`metadata.skill`/`metadata.input`, resultado em `artifacts[0].parts[0].text`); `message/send` responde `submitted` na hora; 401 sem token ou com token errado; tarefas em paralelo e sem limite; sem deduplicação por `messageId`; tarefas perdidas no reinício (`-32001`); SQLite no workflow servido funciona; `context.principal` vazio (descartado em `a2aserver/server.go:209`). Confirma o plano. | `sondas/t10-a2a/`: `mhl serve a2a … servidor`, `curl`, `mhl run cliente.mh` com token certo e errado |
| 2026-12-05 | 00 | F00-CA05 | Atendido: o cliente MHL com `http.post` e o token certo conclui a tarefa, lida por `tasks/get`; o token errado recebe HTTP 401. | `sondas/t10-a2a/cliente.mh` com `SONDA_A2A_TOKEN=token-certo` (exit 0) e `=errado` (exit 1, `HTTP 401`) |
| 2026-12-05 | 00 | F00-T11 | git: criação de ref com `--force-with-lease=<ref>:` teve um único vencedor em 20/20 rodadas, local e por HTTP (`git http-backend` atrás de ponte C# com Basic auth); CAS troca e apaga só com o esperado atual; `mktree` sem stdin dá a árvore vazia; `commit-tree` com JSON; `refs/dracarys/…` aceitas; `archive` de subdiretório + `tar`; credential helper por `GIT_CONFIG_*` sem token no argv. Confirma o plano. GitHub real fica para IN-06. | `sondas/t11-git/`: `origem.mh`, `git.mh` com `SONDA_ORIGEM` local e `http://127.0.0.1:18720/origem.git`, `ponte-http/` |
| 2026-12-05 | 00 | F00-CA03 | Atendido: 20 rodadas de duas criações simultâneas da mesma ref, exatamente um vencedor coerente com o remoto em todas, local e por HTTP. | `sondas/t11-git/git.mh` (step `Corrida` falha se alguma rodada não tiver vencedor único) |
| 2026-12-05 | 00 | F00-T12 | `http.*`: `.json` lê `application/problem+json`; cabeçalhos na forma canônica do Go e `get` sensível a maiúsculas; timeout de env aplicado e lança ao estourar; não-2xx é valor; conexão recusada e DNS lançam; redirecionamento seguido. Confirma o plano. | `sondas/t12-http/`: `servidor-http/` + `mhl run http.mh` |
| 2026-12-05 | 00 | F00-T13 | `agent` com `command` e `timeout` de env e `cwd` por input funciona; timeout mata o CLI; CLI herda o ambiente. `claude` 2.1.337 inicia como uid 1000 no contêiner e, sem credencial ou com chave inválida, sai com 1 e mensagem em stdout. Argumentos não interativos de `codex exec` e `copilot -p` registrados. Edição real pendente de credencial de teste. Confirma o plano. | `sondas/t13-ia/ia.mh` + `cli-simulado.sh`; `docker run node:22-bookworm-slim … su node … claude -p …` |
| 2026-12-05 | 00 | F00-T14 | `time.*` trabalha só em UTC, ignora `TZ` e não converte fusos (limitação confirmada). `TZ=<fuso> date` (BSD e GNU) e `pwsh` 7.4 com `tzdata` dão 10:00 em São Paulo para 13:00Z; `date` aceita fuso inválido sem erro, `pwsh` lança. Confirma o plano, com validação do fuso. | `sondas/t14-fuso/fuso.mh`; `docker run debian:bookworm-slim … date`; `docker run mcr.microsoft.com/powershell … ConvertTimeBySystemTimeZoneId` |
| 2026-12-05 | 00 | F00-T15 | Relatório consolidado, com resumo por premissa (confirmada ou refutada), pendências e forma de reprodução. Seção "Verificação" do spec ajustada aos diretórios `tNN-*`. | `doc/investigacao-mhl-3.md`, seção Resumo |
| 2026-12-05 | 00 | F00-T16 | Quatro solicitações aos mantenedores: fuso horário, `context.principal` no A2A, ambiente do processo filho e timeout no `cmd.exec_all`. | `doc/solicitacoes-mhl/*.md` |
| 2026-12-05 | 00 | F00-CA01 | Atendido: T02 a T14 têm pergunta, programa, comando, saída observada e consequência no relatório. | `doc/investigacao-mhl-3.md`, seções F00-T02 a F00-T14 |
| 2026-12-05 | 00 | F00-CA07 | Atendido: `fuso-horario.md` traz versão testada, impacto, passos, comportamento observado e esperado e critérios de aceite, como pede a seção "Limitações do MHL" da `solucao.md`. | `doc/solicitacoes-mhl/fuso-horario.md` |
| 2026-12-05 | 00 | F00-T17 | Decisões da Fase 00 aprovadas pelo usuário e propagadas: `plano.md` (fatos do MHL 3.0.0, comandos externos, estrutura, Drogon, agendador, notificações, IA, implantação e limitações), Fase 01 (E01, T01, T02, T03, T04, T06, T08, T12, CA10, Verificação), Fase 05 (T06, T09), Fase 07 (T04, T07, T10), Fase 08 (T03), Fase 10 (T01, T02) e Fase 11 (T01, T03, T04, T06). | `grep -rn "F00-T" specs/` |
| 2026-12-05 | 00 | F00-CA06 | Atendido: as três premissas refutadas (T05, T06, T08) têm decisão em "Bloqueios e decisões", aprovada pelo usuário, e os specs afetados estão atualizados. | `specs/progresso.md` (Bloqueios e decisões), `specs/plano.md`, `specs/fase-{01,05,07,08,10,11}-*/spec.md` |
| 2026-12-05 | 00 | Auditoria | `revisor-de-fase` (leitura independente): entregas e CA01, CA03 a CA07 atendidos; CA02 não atendido, porque a linha do token errado do T11 não se reproduzia com o helper `osxkeychain` da configuração de sistema, que guardava o token certo. Recomendações não bloqueantes: versionar o 200×1s e as 10 rodadas, os casos do curl e a sonda do `pwsh`. | o contraexemplo sem o helper vazio em `doc/investigacao-mhl-3.md`, F00-T11 (`security find-internet-password` → exit 0) |
| 2026-12-05 | 00 | F00-T11 (correção) | Helpers de credencial do sistema (`osxkeychain`; no Windows, `manager`) também recebem o token e o gravam no cofre. Com um helper vazio antes do próprio (`-c credential.helper= -c credential.helper=<helper>` ou `GIT_CONFIG_*`), token certo dá exit 0, token errado exit 128 `Authentication failed`, e nada fica no keychain. A entrada criada no keychain durante a sonda foi apagada. | `doc/investigacao-mhl-3.md`, F00-T11: `$ISOLADO … git ls-remote` com token certo e errado, `security find-internet-password` (exit 44) e o contraexemplo sem o helper vazio |
| 2026-12-05 | 00 | Sondas (revisão) | Recomendações da auditoria versionadas: `exec-all.mh` com `SONDA_COMANDOS=200`; `t09-concorrencia/rodar.mh` com `SONDA_RODADAS=10`; `t10-a2a/casos.mh` (bloqueante, recusas, concorrência, reinício); `t14-fuso/fuso-pwsh.mh` (validação por regex, ANSI, fuso inválido). Relatório atualizado com os comandos literais (T03) e a forma de reprodução. | `specs/fase-00-testes-iniciais-mhl/sondas/`; `doc/investigacao-mhl-3.md`, seções T03, T06, T09, T10, T14 e Reprodução |
| 2026-12-05 | 00 | Achado lateral | O runtime mascara no log (`[REDACTED]`) os valores lidos por `env()` de variáveis com `TOKEN`, `SECRET` ou `PASSWORD` no nome, inclusive quando o mesmo texto aparece depois como literal; `API_KEY`, `PASS`, `AUTH`, `PAT`, `SENHA`, `CHAVE` e `CREDENCIAL` não são mascarados. Regra de nome levada ao F01-T09. | `doc/investigacao-mhl-3.md`, "Achado lateral — mascaramento de segredos no log" |
| 2026-12-05 | 00 | Propagação | Reset dos helpers em todo comando `git` com remoto (F01-T04, `plano.md` Comandos externos, F11-T06); credenciais do Dracarys com sufixo `_TOKEN` (F01-T09); regex e ANSI do `pwsh` (F01-T06). | `specs/fase-01-fundacao/spec.md`, `specs/fase-11-windows/spec.md`, `specs/plano.md` |
| 2026-12-05 | 00 | Reauditoria | `revisor-de-fase` reexecutou T03, T06 (200×1s), T09 (10 rodadas e 1000 itens), T10 (`casos.mh`, reinício e `cliente.mh`), T11 por HTTP com o helper vazio e T14 (`pwsh` 7.4.2 com `tzdata` em contêiner): o comportamento bate com o registrado em todos, o Keychain segue sem entrada (exit 44) e nada ficou em `specs/`. Corrigido o texto apontado: `ISOLADO` em array (como string, o bash divide o helper e o zsh perde o `GIT_CONFIG_COUNT`), a saída real `com_valor_[REDACTED]` no T10 e os caminhos de saída em `$TMP` (T10, T12 e `ponte-http/Program.cs`). | `doc/investigacao-mhl-3.md`, seções Reprodução, F00-T03, T06, T09, T10, T11 e T14; forma em array conferida no `/bin/zsh` e no `/bin/bash` com `/usr/bin/env` |
| 2026-12-05 | 00 | Decisões (F00-T11 e achado lateral) | O usuário aprovou o helper vazio antes do helper de env em todo `git` com remoto e o sufixo `_TOKEN` nas credenciais próprias. | Bloqueios e decisões, linhas F00-T11 e achado lateral |
| 2026-12-05 | 00 | F00-CA06 | Reverificado depois da reclassificação do T11 como refutado em parte: as quatro premissas refutadas (T05, T06, T08 e T11) têm decisão aprovada pelo usuário, e os specs afetados estão atualizados. | `specs/progresso.md` (Bloqueios e decisões); `specs/plano.md`; F01-T04, F01-T09, F11-T06; `doc/investigacao-mhl-3.md`, Resumo |
| 2026-12-05 | 00 | F00-CA02 | Atendido: as sondas rodam com `mhl 3.0.0` (host e contêiner linux-arm64 com o tarball oficial `572b5783…`) e reproduzem a saída registrada pelos comandos do relatório; o lint dá `No problems found.` em 23 arquivos, e `t07-timeout-step/expressao.mh` falha de propósito. | reauditoria acima; `for f in */*.mh */servidor/*.mh; do mhl lint "$f"; done` em `sondas/` |
| 2026-12-05 | 00 | Fase concluída | Os sete critérios F00-CA01 a F00-CA07 têm evidência no registro. Pendências externas, já levadas a outras fases: Windows (F11-T06), GitHub real (IN-06) e edição real pelo `claude -p` (Fase 08). | este registro |

## Bloqueios e decisões

| Data | Tipo | Descrição | Situação |
|---|---|---|---|
| 2026-12-05 | Decisão | O escopo é a solução completa, em fases. O Windows é escrito aqui e homologado em host real. | aprovada pelo usuário |
| 2026-12-05 | Decisão | O controle compartilhado usa refs atômicas `refs/dracarys/...` no monorepo. O PR único usa o 422 do GitHub. | aprovada pelo usuário |
| 2026-12-05 | Decisão | O Samwell usa o módulo de IA do Gendry, com credencial própria. | aprovada pelo usuário |
| 2026-12-05 | Decisão | A IA padrão do Gendry é o Claude Code CLI. | aprovada pelo usuário |
| 2026-12-05 | Decisão | O runtime é o MHL 3.0.0. O `~/dev/dracarys-old` não é usado. | aprovada pelo usuário |
| 2026-12-05 | Decisão provisória | A agenda é `HH:MM` com fuso, e os parâmetros agendados vêm de `DROGON_AGENDA_PARAMETROS` (Fase 06). | aguarda confirmação |
| 2026-12-05 | Decisão provisória | O perfil de validação `referencia-gravada` só vale no modo de teste do Samwell no Linux (Fase 09, F09-T06). | aguarda confirmação |
| 2026-12-05 | Decisão provisória | A política de falha da IA no Gendry e a expiração da reserva por `GENDRY_RESERVA_EXPIRACAO` (Fase 08, F08-T05). | aguarda confirmação |
| 2026-12-05 | Decisão (F00-T05) | O processo filho herda todo o ambiente do `mhl`, inclusive credenciais, e o `cmd.exec` não define ambiente. O usuário decidiu **aceitar a herança como risco**: nada é removido do ambiente de automações, builds e CLIs de IA. O wrapper só limita a saída guardada. Solicitação aberta: `doc/solicitacoes-mhl/ambiente-do-processo-filho.md`; quando o MHL oferecer controle de ambiente, o wrapper passa a remover as credenciais. Propagado em `plano.md`, F01-T03, F01-T12 e F08-T03. | aprovada pelo usuário (risco aceito) |
| 2026-12-05 | Decisão (F00-T06) | Um timeout dentro de `cmd.exec_all` derruba o lote inteiro. Na Fase 05, o timeout da tentativa é aplicado por `timeout -k <carência> <limite>` (saída 124 ou 137 → `TIMEOUT`; duração em segundos, sem `ms`), e o `timeout:` do `exec_all` vira rede de segurança maior. Nova variável `DROGON_TIMEOUT_CARENCIA`. Windows na Fase 11 (F11-T04). Propagado em `plano.md`, F01-T08, F05-T06, F05-T09 e F11. | aprovada pelo usuário |
| 2026-12-05 | Correção (F00-T08) | O sha256 do `mhl.data.sqlite` 1.0.0 na release `packages-v1.1.0` é `6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf` (SHA256SUMS publicado). O `32c4499b…` do plano era de um build local. | aplicada em `plano.md` e F01 |
| 2026-12-05 | Decisão (F00-T08) | A extensão não é vendorizada em `src/agentes/.mhl/extensions`: o lock do projeto sombreia o bundle e só traz o binário do host. A fonte única é `src/implantacao/extensoes.pin.json`; o desenvolvimento usa um bundle local por `MHL_BUNDLED_EXTENSIONS`, e a imagem e o instalador Windows levam o bundle ao lado do `mhl`. `.gitignore` (F01-T01) e `.dockerignore` (F10-T01) passam a excluir `.mhl/`. Propagado em `plano.md`, F01-E01, F01-T01, F01-CA10, F05-T09, F10-T01 e F11-T01. | aprovada pelo usuário |
| 2026-12-05 | Decisão (F00-T11) | Todo comando `git` com remoto passa um helper vazio antes do helper do Dracarys, para que o `osxkeychain` ou o `manager` do Git for Windows não gravem o token no cofre do sistema nem autentiquem com um token antigo. Refina a regra de credenciais do `AGENTS.md` sem contrariar o plano. Propagado em `plano.md`, F01-T04 e F11-T06. | aprovada pelo usuário |
| 2026-12-05 | Decisão (achado lateral) | As credenciais com nome definido pelo Dracarys terminam em `_TOKEN`, para serem mascaradas no log. As de nome fixado pelo fornecedor (`ANTHROPIC_API_KEY`, `CODEX_API_KEY`) não são mascaradas e ficam anotadas em `VARIAVEIS.md`. Propagado em F01-T09. | aprovada pelo usuário |
| 2026-12-05 | Observação (F00-T09) | O `Microsoft.Data.Sqlite` 10.0.0 traz o `SQLitePCLRaw.lib.e_sqlite3` 2.1.11, com aviso de segurança alto (`NU1903`, GHSA-2m69-gcr7-jv3q). A versão do pacote na API é escolhida sem esse aviso. Levado ao F02-T01. | pendente (Fase 02) |
