# Plano: implementar o Dracarys (doc/solucao.md) em `src/`

> Plano mestre. O detalhamento de cada fase (entregas, tarefas, resultado esperado e critérios de aceite) está em `specs/fase-XX-*/spec.md`. O progresso é registrado em [`progresso.md`](progresso.md) a cada avanço.

## Contexto

O repositório `/Users/yanjustino/dev/dracarys` hoje só tem a especificação:
- `doc/solucao.md`
- `doc/openapi.yaml`
- `doc/cenarios-de-teste.md`
- `doc/fixtures-de-teste.md`
- `doc/comunicacao-a2a.md`

O objetivo é implementar a solução inteira em `src/`:
- a API HTTP em C# (ASP.NET Core Minimal APIs, .NET 11);
- os quatro agentes em MHL: Drogon, Three-Eyed Raven, Gendry e Samwell Tarly;
- a implantação Linux com Docker e a Windows nativa;
- o pacote `dracarys-<versão>.zip`.

Os cenários de `cenarios-de-teste.md` com as fixtures de `fixtures-de-teste.md` servem de critério de aceite.

### Decisões do usuário
1. **Escopo.** Tudo, em fases, e cada fase é verificada antes da próxima. A modalidade Windows é escrita aqui, mas só pode ser homologada em um host Windows real. A máquina de desenvolvimento é macOS arm64, com Docker, SDKs .NET 9, 10 e 11, git, gh, claude, codex e copilot.
2. **Controle compartilhado.** É feito com refs atômicas `refs/dracarys/...` no próprio monorepo do GitHub. Não há infraestrutura nova.
3. **Samwell Tarly.** Reutiliza o módulo de IA do Gendry, com credencial própria.
4. **IA padrão.** Claude Code CLI (`claude -p`). Codex CLI, Copilot CLI, Anthropic Messages API e OpenAI Responses API são selecionáveis por variável de ambiente.
5. **Runtime.** MHL **3.0.0**, já instalado em `~/.mhl/bin/mhl`. O fonte e o CHANGELOG estão em `~/dev/mhl-lang`.
6. **`~/dev/dracarys-old` fica fora.** Nenhum código, achado ou modelo dele é usado. Tudo parte de `doc/` e das skills do MHL 3.0.0.

### Fatos do MHL 3.0.0 que moldam o desenho
Fontes: skills em `~/dev/mhl-lang/skills/` e `CHANGELOG.md`, conferidas na Fase 00 ([`doc/investigacao-mhl-3.md`](../doc/investigacao-mhl-3.md)).
- **A2A e MCP.** Os clientes saíram do runtime e só funcionam com os pacotes `mhl.a2a` e `mhl.mcp`. Os agentes chamam o Raven por `http.post` JSON-RPC (`message/send` e `tasks/get`), sem pacote. O `mhl serve a2a` (`--addr`, `--token`/`MHL_SERVE_TOKEN`) não mudou. Ele não tem `--state-dir` nem limite de concorrência, não deduplica por `messageId` e perde as tarefas ao reiniciar (`-32001`).
- **SQLite.** Vem do pacote `mhl.data.sqlite` **1.0.0**, da release `packages-v1.1.0`: `…/packages-v1.1.0/mhl-sql-sqlite.tar.gz#sha256=6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf`, conforme o `SHA256SUMS` publicado (F00-T08). A cópia em `~/dev/mhl-lang/src/mhl-packages/dist/release/` é um build local, com outro hash, e não é usada.
  - Métodos: `query`, `queryRow`, `queryValue`, `exec` e `execScript`. Só há escrita com `read_only: false`.
  - Cada chamada roda uma instrução. A exceção é `execScript`, que roda várias em uma transação, sem parâmetros.
  - Os argumentos são variádicos (`Db.query(sql, a, b)`); um array vira **um** argumento, em texto JSON.
  - A extensão **não** é vendorizada no projeto: a instalação traz só o binário do host, e o lock do projeto sombreia o bundle. A fonte única é `src/implantacao/extensoes.pin.json`. O desenvolvimento usa um bundle local por `MHL_BUNDLED_EXTENSIONS`; a imagem Docker e o instalador Windows levam o bundle ao lado do binário (`mhl extension bundle`).
  - A 3.0.0 corrigiu o carregamento de extensões externas no Windows.
- **Durações e timeouts.** Durações não são valores. Desde a 2.3.0, o `timeout:` de `cmd.*`, `http.*` e `time.sleep` aceita uma string vinda de `env()`. `loop … max N` e `spawn concurrency N` exigem literais.
- **`cmd.exec`.** Não aceita `env:` nem stdin. O filho herda **todo** o ambiente do `mhl`, inclusive o do `--env-file`; o usuário aceitou esse risco (F00-T05). O estouro do timeout lança e mata a árvore de processos. O stdout capturado não tem limite.
- **`cmd.exec_all`.** Roda o lote inteiro em paralelo, devolve na ordem de entrada e só retorna quando todos terminam. Um único item que estoura o `timeout:` faz o lote inteiro lançar e perder os demais resultados (F00-T06).
- **Sinais.** SIGTERM e SIGINT cancelam o step em curso, saem com 1 e não rodam `on session_end` (F00-T04).
- **`http.*`.** Os nomes de cabeçalho vêm na forma canônica do Go (`X-Github-Request-Id`), e `headers.get` diferencia maiúsculas (F00-T12).
- **Controle de fluxo.** `break` encerra a execução inteira. Em um loop, `complete()` só encerra a iteração. As `var` são reiniciadas a cada iteração. `while` para em 10000 iterações.
- **Testes.** `Name.run` não aceita workflows `loop`, e os hooks não rodam sob `mhl test`.
- **Argumentos de tool.** Vinculam por posição, e o lint não acusa troca de ordem.
- **`git.rev_parse`.** Devolve o hash curto.
- **`env()`.** Devolve `""` quando a variável está ausente.
- **Estado no checkpoint.** `var`, `mem` e entradas vão para o checkpoint. Credenciais nunca ficam em `var` nem em entradas de workflow servido.

## Desenho

### Princípios
- **Daemons sem `--resume`.** Todo agente de longa duração é um `loop workflow … max <literal grande>`. Cada iteração envolve as chamadas em `try`, registra o erro e chama `complete()`. Um `fail` não capturado derruba o processo, e o supervisor reinicia. `DRACARYS_MAX_CICLOS` encerra com `break` nos testes.
  - O estado durável vive em máquinas de estado por item no SQLite de cada agente: comando, tentativa, issue, entrega e ciclo.
  - Na partida, o agente recupera os itens presos em estados intermediários.
  - Cada agente usa um `--state-dir` próprio e parte com `--env-file` vazio.
- **Lógica em tools.** Os steps ficam com uma ou duas chamadas. A lógica fica em `tool` testada com `mhl test`. Uma tool com mais de três parâmetros recebe um objeto tipado.
- **Validação da configuração.** Cada agente tem um `validar.mh`, executado antes do serviço. No compose, isso é `service_completed_successfully`. Ele também roda no hook `on session_start` do loop.
  - A regra é uma função pura (`problemas(brutos)`) coberta por `mhl test`.
  - `fail` sai uma vez, com o nome e o problema de cada variável e nunca o valor.
  - Vazio conta como ausente. Números passam por regex e `json.parse`.
- **SQLite.**
  - Cada agente tem seu `esquema.sql`, aplicado com `execScript`.
  - `PRAGMA journal_mode=WAL` e `UPDATE … RETURNING` passam por `query` em um handle `read_only:false`.
  - Listas entram como `IN (SELECT value FROM json_each(?1))`.
  - Os bancos ficam em volume nomeado.
  - A API usa o `esquema.sql` do Drogon nos testes, como fonte única.
- **Comandos externos.** Todo `cmd.exec` passa por um wrapper que confere `exit_code`, com timeout vindo de env, e guarda só um trecho final limitado da saída.
  - SHAs completos vêm de `cmd.exec(["git","rev-parse",…])`.
  - O token do GitHub nunca entra em argv: todo comando `git` com remoto usa um credential helper que lê a variável do token, precedido de um helper vazio que zera os helpers de sistema (`osxkeychain`, `manager`), para que o token não seja gravado no cofre do sistema (F00-T11).
  - **Risco aceito pelo usuário (F00-T05):** automações, builds e CLIs de IA herdam o ambiente do agente, inclusive as credenciais dele. A solicitação `doc/solicitacoes-mhl/ambiente-do-processo-filho.md` pede o controle de ambiente; quando existir, o wrapper passa a remover as credenciais.

### Estrutura em `src/`
```
src/
  Dracarys.slnx
  api/Dracarys.Api/                 Minimal API .NET 11 (Microsoft.Data.Sqlite no banco do Drogon)
  api/Dracarys.Api.Tests/           xUnit + WebApplicationFactory
  agentes/                          um projeto MHL (mhlproj.json); a extensão vem do bundle de implantacao/extensoes.pin.json
    comum/   configuracao.mh banco.mh shell.mh git.mh github.mh reservas.mh relogio.mh
             a2a.mh entregas.mh ia.mh automacoes.mh
    drogon/  esquema.sql validar.mh drogon.mh execucao.mh triagem.mh agendador.mh versoes.mh
    raven/   esquema.sql validar.mh sincronizacao.mh
             a2a-drogon/RegistrarIssue.mh  a2a-gendry/AbrirPullRequest.mh  a2a-samwell/RegistrarRelease.mh
    gendry/  esquema.sql validar.mh gendry.mh issue.mh correcao.mh
    samwell/ esquema.sql validar.mh samwell.mh avaliacao.mh migracao.mh publicacao.mh
    operacao/ verificar.mh instalar-windows.mh desinstalar-windows.mh empacotar.mh
  implantacao/
    docker/Dockerfile compose.yml modelos/<agente>.env.modelo
    windows/modelos/<agente>.env.modelo
    manifesto.json
  testes/                           dublês (ferramental de teste, fora da regra "código próprio em MHL")
    GitHubSimulado/                 C#: REST em memória, git smart-HTTP via git http-backend, falhas injetáveis, tokens com escopo
    AplicacaoSimulada/              C#: tabela de pedidos, layouts, barreira, 503, atraso e endpoints de controle
    monorepo-teste/                 automações extrair-pedidos (A/B), -auditoria, -winforms, perfis/, construtor dos commits A e B
    ia-dubles/                      CLI simulado em MHL (`mhl run cli-simulado.mh`)
    e2e/compose.teste.yml + *.test.mh   cenários dirigidos por HTTP, um `describe` por ID de cenário
```
A preparação do repositório já criou na raiz: `.claude/skills/` com as skills do MHL 3.0.0, copiadas de `~/dev/mhl-lang/skills` (os links da `solucao.md` apontam para ela), `.claude/agents/`, `AGENTS.md`, `CLAUDE.md` e `.gitignore`.

### Contratos internos
- **Catálogo do monorepo.**
  - Cada automação tem um manifesto em `automacoes/<id>/dracarys.json`. Ele declara o id, o perfil, o projeto, o tipo, o modelo de argumentos e o modo de resultado.
  - Os perfis ficam em `perfis/<id>.json`.
  - A instância habilita subconjuntos por env.
  - O Drogon grava `automacao` e `perfil` no próprio banco, e a API usa essas tabelas para responder 404, 409 e 422. A API devolve 503 enquanto o catálogo não foi carregado.
- **Contrato da automação.** Parâmetros e resultado passam por arquivos: `--dracarys-parametros <arq>` e `--dracarys-resultado <arq>`. O resultado traz `resumo`, `dados` e `falha.codigo` e vem junto do código de saída.
  - A automação é compilada uma vez por comando, fora do timeout da tentativa, e roda com `dotnet <dll>`.
- **Versões.**
  - O Raven mantém o clone e publica a versão disponível em refs locais (`git update-ref refs/dracarys/disponivel`), que são atômicas.
  - As releases de migração consumidas ficam em `refs/dracarys/catalogo/<automacao>/<versao>`.
  - O Drogon fixa o SHA ao reservar o comando e materializa a versão com `git archive` + `tar` em `trabalho/<comando>/`. Assim, as execuções em andamento continuam na versão com que começaram.
  - As candidatas do Gendry chegam como `candidatas/<id>.tar`, em volume compartilhado e imutável, pelo mesmo caminho.
- **Drogon.**
  - Reserva os comandos de forma atômica: `UPDATE … SET status='em_execucao' WHERE id IN (SELECT … pendente AND automacao_id IN json_each(?) … LIMIT ?) RETURNING *`.
  - O limite de simultaneidade vale por lote, com `cmd.exec_all`. Um item lento retém o lote, e isso fica documentado.
  - O timeout da tentativa é aplicado por item, com `timeout -k <carência> <limite>` do GNU coreutils: o estouro vira saída 124 (ou 137) e `TIMEOUT`. O `timeout:` do `exec_all` é só rede de segurança (F00-T06). O Windows decide a forma equivalente na Fase 11.
  - Cada tentativa tem sua linha e respeita o máximo de tentativas.
  - As listas `repetir` e `abrir_issue` por código de falha vêm da configuração.
  - Sem versão disponível (MO-05), o comando continua `pendente`.
- **Agendador.** Cada automação tem um ou mais horários diários `HH:MM` em um fuso IANA. A lógica é pura e recebe `agora_local`. Uma chave por dia e horário evita comando duplicado.
  - O MHL não converte fusos. `relogio.mh` usa `date` com `TZ` no Linux e `pwsh` 7 (TimeZoneInfo) no Windows, conforme `os.platform()`.
  - O `date` aceita fuso inexistente sem erro e devolve UTC, então o fuso é validado antes: `/usr/share/zoneinfo/<fuso>` no Linux e a exceção do `pwsh` no Windows (F00-T14).
  - `DRACARYS_RELOGIO_DESLOCAMENTO` desloca o relógio, só para testes.
  - A limitação é registrada em `doc/solicitacoes-mhl/fuso-horario.md`, seguindo a regra de limitações da `solucao.md`.
- **GitHub.** `github.mh` cobre cerca de dez endpoints REST com `GITHUB_API_URL` configurável: issues, labels, PRs, refs de branch e releases.
  - Os estados da issue são labels: `dracarys:correcao`, `dracarys:em-andamento` e `dracarys:em-revisao`.
  - Antes de abrir uma issue (EX-09), o Drogon procura as issues abertas com a label e o mesmo `execucao_id`.
  - Antes de criar uma release (MI-05), o Samwell procura a release pela tag.
- **Reservas por refs** (`reservas.mh`).
  - A criação é atômica: `git push --force-with-lease=<ref>: origin <sha>:<ref>`.
  - O conteúdo é um `commit-tree` da árvore vazia, com JSON na mensagem: instância, momento e estado.
  - Para assumir uma reserva, o agente faz compare-and-swap (`--force-with-lease=<ref>:<sha-antigo>`).
  - O Gendry confere a própria ref antes do push e antes de pedir o PR. Isso protege o caso CO-10.
  - Refs usadas:
    - `refs/dracarys/reservas/issue-<n>`, do Gendry;
    - `refs/dracarys/migracao/<AAAA-MM-DD>`, do Samwell, com a automação e o commit de origem;
    - `refs/dracarys/migracao-bloqueios/<automacao>/<commit>`, para MI-04 e MI-07.
  - A identidade vem de `DRACARYS_INSTANCIA_ID`.
- **Notificações.**
  - O Raven roda três `mhl serve a2a`, um por remetente, cada um com seu token em `MHL_SERVE_TOKEN` (fora do argv). O servidor em que a chamada chega identifica o remetente, o que contorna o `context.principal` vazio.
  - Cada servidor publica só a skill daquele remetente.
  - As skills não mexem no clone: conferem a branch pela API REST e registram no SQLite do Raven.
  - Do lado do remetente, há uma tabela única de entregas pendentes (`entregas.mh`). O mesmo id é reenviado até uma resposta terminal.
  - Respostas possíveis:
    - `RegistrarIssue` devolve `registrada`.
    - `AbrirPullRequest` devolve `aberto` (número e URL) ou `revalidar`, quando a branch mudou (MO-08). A unicidade vem do 422 do GitHub, seguido da busca do PR existente (MO-07).
    - `RegistrarRelease` devolve `pendente` até o loop do Raven sincronizar a release e `consumida` depois.
- **IA** (`ia.mh`). Há agentes `cli/claude-code`, `codex` e `copilot`, com `cwd` da branch de trabalho e `timeout:` vindo de env. O modo API usa `http.post` na Anthropic Messages ou na OpenAI Responses.
  - O patch é gravado em arquivo e aplicado com `git apply`.
  - O fornecedor, o modo e o modelo vêm de env.
  - As tentativas por issue ficam no SQLite, sem o `retry` do agente.
  - O Claude Code escreve falhas de autenticação em stdout, com saída 1 (F00-T13).
  - O Samwell reutiliza o módulo.
- **Implantação Linux.**
  - O Dockerfile tem o argumento obrigatório `DRACARYS_DOTNET_SDK_VERSION`. Sem ele, o build para com uma mensagem que cita o nome.
  - O argumento `DRACARYS_DOTNET_RUNTIMES` lista os runtimes dos perfis.
  - A imagem leva o runtime ASP.NET Core 11, o `mhl` 3.0.0 conferido, as extensões em bundle, git, `coreutils`, `tzdata` e os CLIs de IA. O `.dockerignore` exclui `.mhl/`.
  - O manifesto registra as versões instaladas.
  - O compose tem um serviço por processo, todos da mesma imagem e com o mesmo volume: api, drogon, raven-sinc, os três raven-a2a, gendry e samwell, além dos serviços `validar-*`.
- **Implantação Windows.** `instalar-windows.mh` usa `schtasks`: na inicialização para os agentes em segundo plano e no logon da sessão dedicada para o Drogon. A API sobe com `UseWindowsService()`. Os perfis e os runtimes também ficam configurados.
- **Pacote.** `empacotar.mh` gera `dracarys-<versão>.zip` com a imagem (`docker save`), o compose, o instalador Windows, os modelos de variáveis, o manifesto e as instruções.

## Fases

Cada fase termina com `mhl lint src/agentes` limpo, `mhl test` passando, a verificação da fase e um resumo de progresso. Se um teste da Fase 0 invalidar uma decisão de desenho, eu paro e trago a questão ao usuário.

| Fase | Entregas | Cenários que fecha | Verificação |
|---|---|---|---|
| 0. Testes iniciais do MHL 3.0.0 | Programas de teste em `specs/fase-00-testes-iniciais-mhl/sondas/` (ver lista abaixo) e o resultado registrado em `doc/investigacao-mhl-3.md` | — | `mhl run` em cada teste |
| 1. Fundação | Estrutura de `src/`, `mhlproj.json`, `pin.json` do `mhl.data.sqlite` 1.0.0 com sha256 e bundle local, `comum/` (configuração, banco, shell, git, relógio) e os esquemas dos quatro agentes | IN-04 | `mhl lint && mhl test`. `env -i PATH=$PATH mhl run src/agentes/drogon/validar.mh` sai com 1 e cita a variável em stderr. Com `abc` no timeout, cita o formato. |
| 2. API | Os 3 endpoints do OpenAPI, idempotência com hash do corpo, Problem Details com `codigo` e erros 404, 409, 422 e 503 | Exemplos HTTP das fixtures (202 e repetição; 409 `CONFLITO_IDEMPOTENCIA`) | `dotnet test src/api` |
| 3. Dublês de teste | GitHubSimulado, AplicacaoSimulada, automações A, B e auditoria em .NET 8 e o construtor do monorepo de teste | — | `dotnet test src/testes` |
| 4. Sincronização no Raven | Clone, fetch, pull, refs de disponibilidade, retentativa e registro das falhas | MO-01, MO-02, MO-04, MO-05, MO-06 | `mhl test src/agentes/raven` e E2E com git over HTTP e falhas injetadas |
| 5. Execução no Drogon | Catálogo, reserva atômica, materialização, compilação, execução, tentativas, timeout, simultaneidade e classificação | EX-01, EX-05, EX-06, EX-07, EX-08, EX-10, MO-03, IN-02 | `docker compose -f src/testes/e2e/compose.teste.yml up -d --build && mhl test src/testes/e2e` |
| 6. Agendador | Horários diários com fuso e chave por disparo | EX-03, EX-04 | `mhl test` com lógica pura e E2E com deslocamento de relógio |
| 7. Issues e A2A | Abertura de issue sem duplicidade, entregas pendentes e `RegistrarIssue` | EX-09 | E2E |
| 8. Gendry | Parser da issue, reserva por ref, branch, IA CLI e API, validação pela API interna, push, `AbrirPullRequest`, labels e recuperação | CO-01 a CO-10, MO-07, MO-08, IN-01 | E2E com o CLI simulado e a API simulada. Uma corrida de duas instâncias para CO-02. |
| 9. Samwell e consumo de releases | Reserva do dia, seleção, avaliação, migração por IA, validação, tag e release idempotentes, histórico e `RegistrarRelease` com catálogo | MI-01, MI-04, MI-05, MI-07 | E2E com relógio, duas instâncias e reinício |
| 10. Empacotamento Linux | Dockerfile, compose de produção, modelos de variáveis, `verificar.mh` e `empacotar.mh` | IN-07, IN-08, IN-03 (Linux local) | `docker build` sem o argumento falha e cita `DRACARYS_DOTNET_SDK_VERSION`. Com SDK 10 e uma automação net10, a imagem compila e executa. `mhl run src/agentes/operacao/empacotar.mh` gera o zip. |
| 11. Windows (escrito, sem homologação) | `instalar-windows.mh`, Drogon na sessão de desktop, automação Windows Forms de teste e modelos Windows | EX-02, IN-05, MI-02, MI-03, MI-06 e IN-03 Windows ficam pendentes de host Windows | `mhl lint`. A homologação fica documentada. |

Pendentes por dependência externa:
- IN-06 precisa de tokens reais do GitHub;
- a homologação em EC2 precisa de contas AWS;
- os cenários Windows precisam de um host Windows.

Os três pontos ficam registrados no relatório final.

### Testes iniciais da Fase 0 (MHL 3.0.0)
Resultados em [`doc/investigacao-mhl-3.md`](../doc/investigacao-mhl-3.md); decisões em [`progresso.md`](progresso.md#bloqueios-e-decisões).
1. **`on session_start` + `fail()`.** Código de saída e stream de saída. O hook dispara uma vez por execução de loop ou uma vez por iteração?
2. **`env()` e `.env`.** O `env()` distingue variável vazia de ausente? Como desligar o carregamento do `./.env` no Linux e no Windows?
3. **Checkpoint.** O que de `var` e de entradas vai em claro para o checkpoint? Quanto o estado cresce em 1000 iterações de loop? O que acontece com SIGTERM?
4. **`cmd.exec` com timeout vindo de env.**
   - No timeout, ele lança erro ou devolve um valor?
   - Mata a árvore de processos?
   - O `exec_all` aplica o timeout por comando?
   - O processo filho herda o ambiente?
   - Qual o limite de stdout?
5. **Step timeout.** Um `timeout` de step aceita expressão?
6. **SQLite 1.0.0.**
   - Instalação por URL e por `bundle` em linux-arm64 e linux-amd64.
   - Argumentos em forma variádica ou de array.
   - `UPDATE … RETURNING` e WAL por `query`.
   - Escrita concorrente de dois processos `mhl` e do Microsoft.Data.Sqlite.
   - Coluna `JSON`.
7. **`serve a2a`.**
   - Tarefas concorrentes.
   - Recusa sem token.
   - Envelope `message/send` com `metadata.skill` e `metadata.input`, e depois `tasks/get`.
   - Workflow servido que usa a extensão SQLite.
8. **git.**
   - Duas criações concorrentes da mesma ref em repositório bare local, das quais exatamente uma vence.
   - Compare-and-swap.
   - `commit-tree` da árvore vazia.
   - `git archive` + `tar -xf`.
   - O mesmo com `git http-backend`.
9. **`http.*`.** `.json` em `application/problem+json`, maiúsculas e minúsculas nos cabeçalhos e timeout vindo de env.
10. **Agentes de IA.** `claude -p` como usuário não-root no contêiner, com `--permission-mode acceptEdits`. Um agente com `command: env(...)` e `cwd` vindo de um input.

### Atualizações na documentação
As decisões entram na `solucao.md`, com mudanças mínimas, em uma seção "Decisões de implementação":
- reservas por refs;
- Raven com A2A por remetente;
- credencial de IA do Samwell nas credenciais mínimas;
- IA padrão Claude Code;
- agenda `HH:MM` com fuso;
- contrato da automação por arquivos;
- dublês de teste em C# como ferramental;
- compose com um serviço por processo a partir de uma única imagem.

As limitações do MHL vão para `doc/solicitacoes-mhl/`, no formato que a `solucao.md` exige (versão testada, passos, comportamento observado e esperado, critérios de aceite):
- conversão de fuso horário;
- `context.principal` vazio no A2A (confirmado na 3.0.0);
- controle do ambiente do processo filho;
- resultado por comando quando um item do `cmd.exec_all` estoura o timeout.

As quatro foram escritas na Fase 00 (F00-T16).

## Verificação de ponta a ponta (final)
1. `mhl lint src/agentes` imprime `No problems found.`, e `mhl test src/agentes` sai com 0.
2. `dotnet test src/Dracarys.slnx` passa (API e dublês).
3. `docker compose -f src/testes/e2e/compose.teste.yml up -d --build` sobe o stack com GitHubSimulado e AplicacaoSimulada. Em seguida, `mhl test src/testes/e2e` roda os cenários EX, MO, CO, MI e IN cobertos. A imagem é construída em `linux/amd64` para casar com o perfil `linux-dotnet8-x64` das fixtures.
4. O fluxo IN-01 é conferido à mão: execução que falha (layout alterado) → issue no GitHubSimulado → PR #100 aberto pelo Raven → label Em revisão.
5. `docker build` sem `DRACARYS_DOTNET_SDK_VERSION` falha com a mensagem. `empacotar.mh` gera `dracarys-<versão>.zip`, e a verificação inicial (`verificar.mh`) passa no stack local.
6. O relatório final lista os cenários pendentes e o motivo de cada um: Windows, tokens reais do GitHub e EC2.
