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
- o pacote `dracarys-<version>.zip`.

Os cenários de `cenarios-de-teste.md` com as fixtures de `fixtures-de-teste.md` servem de critério de aceite.

### Decisões do usuário
1. **Escopo.** Tudo, em fases, e cada fase é verificada antes da próxima. A modalidade Windows é escrita aqui, mas só pode ser homologada em um host Windows real. A máquina de desenvolvimento é macOS arm64, com Docker, SDKs .NET 9, 10 e 11, git, gh, claude, codex e copilot.
2. **Controle compartilhado.** É feito com refs atômicas `refs/dracarys/...` no próprio monorepo do GitHub. Não há infraestrutura nova.
3. **Samwell Tarly.** Reutiliza o módulo de IA do Gendry, com credencial própria. Porta para o .NET moderno no Linux as automações em .NET Framework, de qualquer versão, e em .NET anterior ao destino, e entrega a migração em um pull request para validação humana, sem release (decisão do usuário de 2026-12-06).
4. **IA padrão.** Claude Code CLI (`claude -p`). Codex CLI, Copilot CLI, Anthropic Messages API e OpenAI Responses API são selecionáveis por variável de ambiente.
5. **Runtime.** MHL **3.5.1**, já instalado em `~/.mhl/bin/mhl`, com o `mhl.data.sqlite` 1.0.1 da `packages-v1.4.0`. O projeto começou no 3.0.0, adotou o 3.1.0 em 2026-12-06, quando ele atendeu as seis solicitações da Fase 00, o 3.2.0 em 2026-12-07, quando ele atendeu a solicitação 7, e o 3.5.1 em 2026-12-09, que lista o `mhl.a2a` 1.2.0 da solicitação 9 e traz o log das skills servidas da solicitação 10. O fonte e o CHANGELOG estão em `~/dev/mhl-lang`.
6. **`~/dev/dracarys-old` fica fora.** Nenhum código, achado ou modelo dele é usado. Tudo parte de `doc/` e das skills do MHL, copiadas em `.claude/skills/` (hoje as da 3.5.1).

### Fatos do MHL 3.5.1 que moldam o desenho
Fontes: skills em `~/dev/mhl-lang/skills/` e `CHANGELOG.md`, conferidas na Fase 00 e nas verificações do 3.1.0, do 3.2.0, do 3.3.1 e do 3.5.1 ([`doc/investigacao-mhl-3.md`](../doc/investigacao-mhl-3.md)). Os itens marcados com uma versão mudaram nela; os demais valem desde o 3.0.0.
- **A2A e MCP.** Os clientes saíram do runtime e só funcionam com os pacotes `mhl.a2a` e `mhl.mcp`. Hoje os agentes chamam o Raven pelo cliente próprio `common/a2a.mh`, por `http.post` JSON-RPC (`message/send` e `tasks/get`). O `mhl.a2a` 1.0.0 não enviava `metadata.skill` nem `metadata.input`, esperava a tarefa terminar e só expunha o erro como texto ([solicitação 8](../doc/solicitacoes-mhl/resolvidas/cliente-a2a.md)). O 1.1.0 resolveu os três pontos, mas fixava em 60 s o prazo de cada requisição ([solicitação 9](../doc/solicitacoes-mhl/resolvidas/timeout-do-cliente-a2a.md)).
  - O `mhl.a2a` 1.2.0 aceita `timeout:` na declaração e em cada chamada, e resolveu a solicitação 9. A troca do cliente próprio pelo pacote é a tarefa F07-T12.
  - Desde a 3.2.0, os ids `mhl.*` são reservados aos pacotes que o runtime lista. O 3.5.1 lista a `packages-v1.4.0`, então `mhl extension install mhl.a2a` instala o 1.2.0 sem `--allow-unofficial`.
  - Desde a 3.3.0, uma propriedade que a extensão não declara é erro, no `mhl lint` e na execução.
  - O `mhl serve a2a` (`--addr`, `--token`/`MHL_SERVE_TOKEN`) não mudou na chamada. Desde a 3.2.0, a resposta traz a saída da skill também como parte `data`. Desde a 3.3.1, o `log()` e o `log.*` das skills servidas saem no stdout do servidor, com o prefixo `[<skill> task=<id>]`.
  - O servidor não tem `--state-dir` nem limite de concorrência, não deduplica por `messageId` e perde as tarefas ao reiniciar (`-32001`).
  - Desde a 3.1.0, `--principal-header` passa um cabeçalho para `context.principal`, mas confia em quem tiver o token, que é um só por servidor.
- **SQLite.** Vem do pacote `mhl.data.sqlite` **1.0.1**, da release `packages-v1.4.0`: `…/packages-v1.4.0/mhl-sql-sqlite.tar.gz#sha256=2bafa4915f9a8e94f99794ee96df59d17446c3936d1c561ce5b5470b87b73ecf`, conforme o `SHA256SUMS` publicado.
  - A versão é a mesma da `packages-v1.1.1`, mas o arquivo foi gerado de novo, com outro sha256. O pin segue a release que o runtime lista, porque desde a 3.2.0 o `mhl extension bundle` recusa um pacote `mhl.*` que não seja o da lista oficial. O 3.5.1 recusa o pin da `packages-v1.1.1`.
  - A cópia em `~/dev/mhl-lang/src/mhl-packages/dist/release/` é um build local, com outro hash, e não é usada (F00-T08).
  - Cada declaração `extension data` tem a própria conexão, e um `path` calculado segue cada chamada (1.0.1). O 1.0.0 abria um único banco por processo (F01-T05; [solicitação](../doc/solicitacoes-mhl/resolvidas/sqlite-um-banco-por-processo.md), atendida). A declaração continua única, `Sqlite`, em `common/db.mh`: `Db.open(Agent.X)` escolhe o banco do agente, com o caminho lido de `<AGENT>_DB` no ponto de uso, e pode trocar de agente no mesmo processo. Nos testes, cada agente tem o próprio arquivo.
  - Métodos: `query`, `queryRow`, `queryValue`, `exec` e `execScript`. Só há escrita com `read_only: false`.
  - Cada chamada roda uma instrução. A exceção é `execScript`, que roda várias em uma transação, sem parâmetros.
  - Os argumentos são variádicos (`Db.query(sql, a, b)`); um array vira **um** argumento, em texto JSON.
  - A extensão **não** é vendorizada no projeto: a instalação traz só o binário do host, e o lock do projeto sombreia o bundle. A fonte única é `src/deployment/extensions.pin.json`. O desenvolvimento usa um bundle local por `MHL_BUNDLED_EXTENSIONS`; a imagem Docker e o instalador Windows levam o bundle ao lado do binário (`mhl extension bundle`).
  - A 3.0.0 corrigiu o carregamento de extensões externas no Windows.
- **Durações e timeouts.** Durações não são valores. Desde a 2.3.0, o `timeout:` de `cmd.*`, `http.*` e `time.sleep` aceita uma string vinda de `env()`. `loop … max N` e `spawn concurrency N` exigem literais.
- **`cmd.exec`.** Não aceita stdin. Desde a 3.1.0, aceita `env:`, `env_remove:` e `env_clear:`, também como propriedades de agentes `cli/*`; sem eles, o filho herda **todo** o ambiente do `mhl`, inclusive o do `--env-file` (F00-T05). O estouro do timeout lança e mata o grupo de processos com SIGKILL, sem carência; com `on_timeout: "result"` (3.1.0), devolve `{exit_code: -1, timed_out: true}` em vez de lançar. O stdout capturado não tem limite.
- **`cmd.exec_all`.** Roda o lote inteiro em paralelo, devolve na ordem de entrada e só retorna quando todos terminam. Um único item que estoura o `timeout:` faz o lote inteiro lançar e perder os demais resultados (F00-T06). Com `on_timeout: "result"` (3.1.0), cada item volta com o próprio resultado, e o que estourou vem com `timed_out: true`.
- **Processo em segundo plano.** O MHL não tem um `cmd` que volte antes de o processo terminar. `cmd.exec(["sh", "-c", "nohup … </dev/null >arquivo 2>&1 &"])` volta na hora, o processo segue depois do fim do `mhl run` que o lançou e o `env_remove:` vale para ele. Como PID 1 de um contêiner, o `mhl` não recolhe os processos que ficam órfãos: sem um init (`init: true` no Compose), eles viram zumbis (sonda `mhl-3.1.0/detach/`, macOS e Linux).
- **Sinais.** SIGTERM e SIGINT cancelam o step em curso, saem com 1 e não rodam `on session_end` (F00-T04).
- **`http.*`.** Os nomes de cabeçalho vêm na forma canônica do Go (`X-Github-Request-Id`), e `headers.get` diferencia maiúsculas (F00-T12).
- **Controle de fluxo.** `break` encerra a execução inteira. Em um loop, `complete()` só encerra a iteração. As `var` são reiniciadas a cada iteração. `while` para em 10000 iterações.
- **Testes.** `Name.run` não aceita workflows `loop`, e os hooks não rodam sob `mhl test`.
- **Argumentos de tool.** Vinculam por posição, e o lint não acusa troca de ordem.
- **`git.rev_parse`.** Devolve o hash curto.
- **`env()`.** Devolve `""` quando a variável está ausente. Com `sensitive: true` (3.1.0), o valor é mascarado em toda saída seguinte e o checkpoint guarda só a referência `env("NAME")`, qualquer que seja o nome. Um valor em branco nunca é mascarado (3.2.0), e um valor curto é trocado onde quer que o texto apareça; em `command` e `args` de agente, o valor em branco é recusado como o ausente (3.2.0). Sem isso, vale a regra automática por nome e tamanho (achado lateral da Fase 00).
  - Numa propriedade de extensão e em `command`, `args`, `env`, `cwd` e `log` de agente, um `env()` sem padrão é obrigatório e mascarado. Até um valor curto, como o `2s` de um prazo, é trocado onde aparecer.
  - Com `sensitive: false` (3.3.0), ele continua obrigatório e só a regra automática o mascara. É o caso da URL e do prazo numa declaração `extension a2a` (sonda `mhl-a2a-1.2.0/`).
  - Uma propriedade que o pacote declara sensível, como o `headers:` de credencial do `mhl.a2a`, é mascarada de qualquer forma.
- **`time.*`.** `time.format` e `time.parse` aceitam `zone:` com um nome IANA (3.1.0), com horário de verão e a base de fusos embutida no `mhl`. Fuso desconhecido, `""` e `"Local"` lançam. Sem `zone:`, tudo é UTC.
- **Estado no checkpoint.** `var`, `mem` e entradas vão para o checkpoint. Credenciais nunca ficam em `var` nem em entradas de workflow servido.
- **Timeout de step dentro de tools (3.4.0).** O `timeout` de um step e o cancelamento de uma execução passaram a alcançar as chamadas `cmd`, `git`, `http`, de agente e de extensão feitas dentro de um método de `tool`, de um hook de agente ou de uma lambda. Os daemons não usam timeout de step, então nada muda neles.
- **Recursos do 3.4.0 fora do desenho.** Nenhum destes recursos é usado pelo desenho atual. Adotar qualquer um é decisão do usuário:
  - model engines (`engine:` com uma `extension model` e `tools:`);
  - `sandbox:` em agentes `cli/*` e em `cmd.exec`, que exige Docker ou Podman;
  - `eval` e `mhl eval`;
  - `guard` em agentes;
  - tracing por `MHL_TELEMETRY` (pacote `mhl.otel`).

## Desenho

### Princípios
- **Daemons sem `--resume`.** Todo agente de longa duração (Drogon, Raven, Gendry e Samwell) é um `loop workflow` sem `max` no cabeçalho, que roda até o processo ser parado (decisão do usuário de 2026-12-06). O `break` de `DRACARYS_MAX_CYCLES` é obrigatório: sem `max` e sem `break`, o lint avisa que o loop não tem como parar. Cada iteração envolve as chamadas em `try`, registra o erro e chama `complete()`. Um `fail` não capturado derruba o processo, e o supervisor reinicia. `DRACARYS_MAX_CYCLES` encerra com `break` nos testes.
  - O estado durável vive em máquinas de estado por item no SQLite de cada agente: comando, tentativa, issue, entrega e ciclo.
  - Na partida, o agente recupera os itens presos em estados intermediários.
  - Cada agente usa um `--state-dir` próprio e parte com `--env-file` vazio.
- **Drogon contínuo, com uma vaga por comando.** O Drogon é um `loop workflow` de longa duração, como os demais agentes (decisão do usuário de 2026-12-06, que substitui o Drogon por ciclos de 2026-12-05). Cada iteração do loop principal, `drogon/drogon.mh`:
  - recupera os órfãos;
  - recarrega o catálogo quando `refs/dracarys/available` muda;
  - reserva até o número de vagas livres;
  - dispara um processo de execução para cada comando reservado, sem esperar por ele;
  - faz a triagem dos comandos terminados e processa as entregas;
  - espera 2 s quando não houve trabalho.

  Os comandos da API são atendidos em segundos.
  - **Processo de execução.** `drogon/worker.mh --input command=<id>` cuida de um único comando: materializa a versão, confere o perfil, compila, roda as tentativas com timeout e grava o resultado. A vaga se libera quando ele grava o status terminal, sem esperar os demais comandos.
  - **Disparo.** Usa `sh -c 'nohup … &'` pelo `Shell`, com a saída em `logs/worker/<command>.log`, e volta na hora (sonda `detach/`). No Windows, usa `Start-Process`, homologado na Fase 11.
  - **Sem credenciais.** O processo de execução não recebe credenciais (`env_remove:`). Por isso não roda `require_valid`, que exige os tokens; a triagem, a issue e as entregas ficam no loop principal.
  - **Limite e prazo.** O limite de simultaneidade é global, contado no banco pelo mesmo `UPDATE … RETURNING` da reserva. Cada reserva tem prazo (`reserved_until`), e só um `running` com prazo vencido é órfão.
  - **Gravação condicionada.** O processo de execução grava o resultado só se a reserva ainda for dele: `status='running' AND reserved_until=<o prazo que recebeu>`. Se ele morrer, o comando fica órfão até o prazo vencer, e a recuperação o devolve à fila.
- **Lógica em tools.** Os steps ficam com uma ou duas chamadas. A lógica fica em `tool` testada com `mhl test`. A configuração que um método usa chega num objeto tipado (por exemplo, `CycleSettings`), e os demais argumentos vão por posição, com testes que cobrem a ordem: o MHL liga os argumentos de tool por posição, e o lint não acusa a troca de dois valores do mesmo tipo (decisão do usuário de 2026-12-08, que substituiu a regra "uma tool com mais de três parâmetros recebe um objeto tipado").
- **Validação da configuração.** Cada agente tem um `validate.mh`, executado antes do serviço. No compose, isso é `service_completed_successfully`. Ele também roda no hook `on session_start` do loop.
  - A regra é uma função pura (`problems(raw)`) coberta por `mhl test`.
  - `fail` sai uma vez, com o nome e o problema de cada variável e nunca o valor.
  - Vazio conta como ausente. Números passam por regex e `json.parse`.
- **SQLite.**
  - Cada agente tem seu `schema.sql`, aplicado com `execScript`.
  - `PRAGMA journal_mode=WAL` e `UPDATE … RETURNING` passam por `query` em um handle `read_only:false`.
  - Listas entram como `IN (SELECT value FROM json_each(?1))`.
  - Os bancos ficam em volume nomeado.
  - A API usa o `schema.sql` do Drogon nos testes, como fonte única.
- **Comandos externos.** Todo `cmd.exec` passa por um wrapper que confere `exit_code`, com timeout vindo de env, e guarda só um trecho final limitado da saída.
  - SHAs completos vêm de `cmd.exec(["git","rev-parse",…])`.
  - O token do GitHub nunca entra em argv: todo comando `git` com remoto usa um credential helper que lê a variável do token, precedido de um helper vazio que zera os helpers de sistema (`osxkeychain`, `manager`), para que o token não seja gravado no cofre do sistema (F00-T11).
  - **Ambiente dos filhos (F00-T05, revisto com o 3.1.0):** o wrapper remove do ambiente de todo processo filho as credenciais conhecidas do Dracarys, de uma lista única no código. Cada chamada declara as que precisa (`env_keep`): o `git` com remoto mantém o token do agente, e o CLI de IA, a chave do fornecedor. O risco aceito antes do 3.1.0 deixou de existir.

### Estrutura em `src/`
```
src/
  Dracarys.slnx
  api/Dracarys.Api/                 Minimal API .NET 11 (Microsoft.Data.Sqlite no banco do Drogon)
  api/Dracarys.Api.Tests/           xUnit + WebApplicationFactory
  agents/                           um projeto MHL (mhlproj.json); a extensão vem do bundle de deployment/extensions.pin.json
    README.md índice: agente → entradas → quem roda cada uma
    common/   config.mh variables.mh db.mh shell.mh git.mh tar.mh github.mh reservations.mh clock.mh
              a2a.mh deliveries.mh ai.mh automations.mh       tests/
    tests/    support.mh, configs.mh, testes entre agentes (startup, schemas, variables) e fixtures/
    drogon/   README.md schema.sql worker.input.json  ▶ drogon.mh worker.mh validate.mh
              lib/ execution.mh triage.mh versions.mh issues.mh       tests/
    raven/    README.md schema.sql  ▶ sync.mh validate.mh
              ▶ a2a-drogon/RegisterIssue.mh  a2a-gendry/OpenPullRequest.mh  a2a-samwell/OpenPullRequest.mh
              lib/ sync-tools.mh       tests/
    gendry/   README.md schema.sql worker.input.json  ▶ gendry.mh worker.mh validate.mh
              lib/ issue.mh fix.mh fix-rules.mh fix-records.mh fix-work.mh fix-log.mh loop.mh workers.mh       tests/
    samwell/  README.md schema.sql  ▶ samwell.mh validate.mh
              lib/ cycle.mh selection.mh assessment.mh migration.mh verification.mh publication.mh history.mh   tests/
    operations/ ▶ verify.mh install-windows.mh uninstall-windows.mh package.mh
  deployment/
    extensions.pin.json
    docker/Dockerfile compose.yml templates/<agent>.env.template
    windows/templates/<agent>.env.template
    manifest.json
  tests/                            dublês (ferramental de teste, fora da regra "código próprio em MHL")
    FakeGitHub/                     C#: REST em memória, git smart-HTTP via git http-backend, falhas injetáveis, tokens com escopo
    FakeTargetApp/                  C#: tabela orders, layouts, barreira, 503, atraso e endpoints de controle
    test-monorepo/                  automações extract-orders (A/B), -audit, -winforms, profiles/, construtor dos commits A e B
    fake-ai/                        CLI simulado em MHL (`mhl run fake-cli.mh`)
    e2e/compose.test.yml + *.test.mh   cenários dirigidos por HTTP, um `describe` por ID de cenário
```
Na raiz de cada agente ficam só as entradas (▶, os arquivos que `mhl run` ou `mhl serve` inicia), o `schema.sql` e um `README.md` que diz quem roda cada entrada. As tools ficam em `lib/`, e os testes em `tests/` (decisão do usuário de 2026-12-06). Os caminhos dos serviços não mudam, porque as entradas continuam na raiz.

A preparação do repositório já criou na raiz: `.claude/skills/` com as skills do MHL (3.0.0, atualizadas para a 3.1.0 em 2026-12-06, para a 3.2.0 em 2026-12-07 e para a 3.5.1 em 2026-12-09), copiadas de `~/dev/mhl-lang/skills` (os links da `solucao.md` apontam para ela), `.claude/agents/`, `AGENTS.md`, `CLAUDE.md` e `.gitignore`.

### Contratos internos
- **Catálogo do monorepo.**
  - A raiz do monorepo tem o índice `dracarys.json`, com `automations` (id → caminho do manifesto) e `profiles` (id → caminho do perfil). Só o que o índice lista entra no catálogo (decisão do usuário de 2026-12-06).
  - Cada automação tem um manifesto `dracarys.json` na sua pasta, que pode ficar em qualquer lugar do monorepo. Ele declara o id (igual ao id do índice), o perfil, o projeto (relativo à pasta do manifesto), o tipo, o modelo de argumentos e o modo de resultado. O monorepo de teste usa `automations/<id>/dracarys.json` e `profiles/<id>.json`.
  - O id do perfil é a chave no índice.
  - Um manifesto ou um perfil ausente ou inválido afeta só aquela automação ou aquele perfil. Uma versão sem índice, ou com o índice inválido, não carrega catálogo: o Drogon mantém o anterior e registra o erro.
  - A instância habilita subconjuntos por env.
  - O Drogon grava `automation` e `profile` no próprio banco, e a API usa essas tabelas para responder 404, 409 e 422. A API devolve 503 enquanto nenhum catálogo foi carregado.
  - O processo de execução acha a pasta da automação e o perfil pelo índice da versão fixada e materializa só o índice, a pasta e os perfis listados.
- **Contrato da automação.** Parâmetros e resultado passam por arquivos: `--dracarys-parameters <file>` e `--dracarys-result <file>`. O resultado traz `summary`, `data` e `failure.code` e vem junto do código de saída.
  - A automação é compilada uma vez por comando, fora do timeout da tentativa, e roda com `dotnet <dll>`.
- **Versões.**
  - O Raven mantém o clone e publica a versão disponível em refs locais (`git update-ref refs/dracarys/available`), que são atômicas.
  - O Drogon fixa o SHA no início do processo de execução, logo depois da reserva, e materializa a versão com `git archive` + `bsdtar` em `work/<command>/`. Assim, as execuções em andamento continuam na versão com que começaram.
  - O programa de extração é o `bsdtar`, que no Windows se chama `tar.exe` (decisão do usuário de 2026-12-06). O GNU tar do Ubuntu 26.04 falha sob o Rosetta, e a imagem E2E `linux/amd64` roda emulada no Mac.
  - As candidatas do Gendry chegam como `candidates/<id>.tar`, em volume compartilhado e imutável, pelo mesmo caminho.
- **Drogon.**
  - Reserva os comandos de forma atômica: `UPDATE … SET status='running', reserved_until=? WHERE id IN (SELECT … pending AND automation_id IN json_each(?) … LIMIT max(0, ? - <running com prazo válido>)) RETURNING *`.
  - O limite de simultaneidade é global e contado no banco. Cada comando reservado roda no próprio processo de execução, e a vaga se libera quando ele grava o resultado: um comando lento não retém os demais.
  - O timeout da tentativa é aplicado no processo de execução. No Linux, com `timeout -k <grace> <limit>` do GNU coreutils, que dá à automação uma carência entre o SIGTERM e o SIGKILL: o estouro vira saída 124 (ou 137) e `TIMEOUT`. O `timeout:` do `cmd.exec` é só rede de segurança, com `on_timeout: "result"`. No Windows não há SIGTERM para processo sem console, e o `timeout:` do `cmd.exec` com `on_timeout: "result"` é o próprio timeout da tentativa (Fase 11).
  - Cada tentativa tem sua linha e respeita o máximo de tentativas.
  - As listas `retry` e `open_issue` por código de falha vêm da configuração.
  - Sem versão disponível (MO-05), o comando continua `pending`.
- **Sem agendamento.** O Dracarys não agenda execuções (decisão do usuário de 2026-12-06, que substitui o agendamento pelo sistema operacional de 2026-12-05 e o disparo que só enfileirava). O Drogon executa só o que a API grava: comandos `manual`, de `POST /v1/executions`, e `validation`. Quem precisa de um horário usa um agendador externo que chama a API pelo gateway (cron no Linux, Agendador de Tarefas no Windows), com uma `Idempotency-Key` por horário e os parâmetros calculados por ele. É orientação do `INSTALL.md` (F10-T06), sem código do Dracarys: não há `enqueue.mh`, serviço `drogon-scheduler`, `supercronic`, crontab, origem `scheduled` nem `schedule_key`.
- **Relógio.** `clock.mh` converte para o fuso com `time.format(…, zone:)` e valida o fuso pela própria conversão, igual no Linux, no macOS e no Windows; serve ao ciclo diário do Samwell. Antes do 3.1.0, usava `date` com `TZ` e `pwsh` 7 (F00-T14; [solicitação](../doc/solicitacoes-mhl/resolvidas/fuso-horario.md), atendida).
  - `DRACARYS_CLOCK_OFFSET` desloca o relógio, só para testes.
- **GitHub.** `github.mh` cobre cerca de dez endpoints REST com `GITHUB_API_URL` configurável: issues, labels, PRs e refs de branch.
  - Os estados da issue são labels: `dracarys:fix`, `dracarys:in-progress` e `dracarys:in-review`, além de `dracarys:fix-failed`, que tira a issue da fila até um humano remover a label (F08-T05).
  - Antes de abrir uma issue (EX-09), o Drogon procura as issues abertas com a label e o mesmo `execution_id`.
  - Antes de selecionar uma automação, o Samwell lista os PRs de migração dela: um PR aberto, ou fechado sem merge no commit de origem atual, a deixa fora da seleção (MI-09).
- **Reservas por refs** (`reservations.mh`).
  - A criação é atômica: `git push --force-with-lease=<ref>: origin <sha>:<ref>`.
  - O conteúdo é um `commit-tree` da árvore vazia, com JSON na mensagem: instância, momento e estado.
  - Para assumir uma reserva, o agente faz compare-and-swap (`--force-with-lease=<ref>:<sha-antigo>`).
  - O Gendry confere a própria ref antes do push e antes de pedir o PR. Isso protege o caso CO-10.
  - Refs usadas:
    - `refs/dracarys/reservations/issue-<n>`, do Gendry;
    - `refs/dracarys/migration/<YYYY-MM-DD>`, do Samwell, com a automação e o commit de origem;
    - `refs/dracarys/migration-blocks/<automation>/<commit>`, para MI-04 e MI-07.
  - A identidade vem de `DRACARYS_INSTANCE_ID`.
- **Notificações.**
  - O Raven roda três `mhl serve a2a`, um por remetente, cada um com seu token em `MHL_SERVE_TOKEN` (fora do argv). O servidor em que a chamada chega identifica o remetente. O `--principal-header` da 3.1.0 não substitui esse desenho: com um token só, um remetente poderia se declarar outro (decisão do usuário de 2026-12-06).
  - Cada servidor publica só a skill daquele remetente.
  - As skills não mexem no clone: conferem a branch pela API REST e registram no SQLite do Raven.
  - Do lado do remetente, há uma tabela única de entregas pendentes (`deliveries.mh`). O mesmo id é reenviado até uma resposta terminal.
  - Respostas possíveis:
    - `RegisterIssue` devolve `registered`.
    - `OpenPullRequest` devolve `opened` (número e URL) ou `revalidate`, quando a branch mudou (MO-08). A unicidade vem do 422 do GitHub, seguido da busca do PR existente (MO-07).
    - Toda skill do Raven devolve `retry` (com `reason`) numa falha passageira, como o banco ocupado. A entrega volta a `pending` e é reenviada com o mesmo id; `failed` e `rejected` são recusas definitivas (F07-T11).
- **IA** (`ai.mh`). Há agentes `cli/claude-code`, `codex` e `copilot`, com `cwd` da branch de trabalho e `timeout:` vindo de env. O modo API usa `http.post` na Anthropic Messages ou na OpenAI Responses.
  - O patch é gravado em arquivo e aplicado com `git apply`.
  - O fornecedor, o modo e o modelo vêm de env.
  - As tentativas por issue ficam no SQLite, sem o `retry` do agente.
  - O Claude Code escreve falhas de autenticação em stdout, com saída 1 (F00-T13).
  - O Samwell reutiliza o módulo.
- **Implantação Linux.**
  - O Dockerfile tem o argumento obrigatório `DRACARYS_DOTNET_SDK_VERSION`. Sem ele, o build para com uma mensagem que cita o nome.
  - O argumento `DRACARYS_DOTNET_RUNTIMES` lista os runtimes dos perfis.
  - A imagem leva o runtime ASP.NET Core 11, o `mhl` 3.5.1 conferido, as extensões em bundle, git, `bsdtar` (`libarchive-tools`), `coreutils`, `tzdata` (os fusos do sistema que as automações .NET leem; o `mhl` tem a própria base de fusos) e os CLIs de IA. O `.dockerignore` exclui `.mhl/`.
  - O manifesto registra as versões instaladas.
  - O compose tem um serviço por processo, todos da mesma imagem e com o mesmo volume: api, drogon, raven-sync, os três raven-a2a, gendry e samwell, além dos serviços `validate-*`. O serviço `drogon` roda o loop contínuo, com `init: true` para recolher os processos de execução.
- **Implantação Windows.** `install-windows.mh` usa `schtasks`: na inicialização para os agentes em segundo plano e, para o Drogon, uma tarefa no logon da sessão dedicada, que roda o loop contínuo. Não há tarefa de execução agendada. A API sobe com `UseWindowsService()`. Os perfis e os runtimes também ficam configurados.
- **Pacote.** `package.mh` gera `dracarys-<version>.zip` com a imagem (`docker save`), o compose, o instalador Windows, os modelos de variáveis, o manifesto e as instruções.

## Fases

Cada fase termina com `mhl lint src/agents` limpo, `mhl test` passando, a verificação da fase e um resumo de progresso. Se um teste da Fase 0 invalidar uma decisão de desenho, eu paro e trago a questão ao usuário.

| Fase | Entregas | Cenários que fecha | Verificação |
|---|---|---|---|
| 0. Testes iniciais do MHL 3.0.0 | Programas de teste em `specs/fase-00-testes-iniciais-mhl/sondas/` (ver lista abaixo) e o resultado registrado em `doc/investigacao-mhl-3.md` | — | `mhl run` em cada teste |
| 1. Fundação | Estrutura de `src/`, `mhlproj.json`, `pin.json` do `mhl.data.sqlite` com sha256 e bundle local, `common/` (configuração, banco, shell, git, relógio) e os esquemas dos quatro agentes | IN-04 | `mhl lint && mhl test`. `env -i PATH=$PATH mhl run src/agents/drogon/validate.mh` sai com 1 e cita a variável em stderr. Com `abc` no timeout, cita o formato. |
| 2. API | Os 3 endpoints do OpenAPI, idempotência com hash do corpo, Problem Details com `code` e erros 404, 409, 422 e 503 | Exemplos HTTP das fixtures (202 e repetição; 409 `IDEMPOTENCY_CONFLICT`) | `dotnet test src/Dracarys.slnx --filter "FullyQualifiedName~Dracarys.Api"` |
| 3. Dublês de teste | FakeGitHub, FakeTargetApp, automações A, B e auditoria em .NET 8 e o construtor do monorepo de teste | — | `dotnet test src/tests` |
| 4. Sincronização no Raven | Clone, fetch, pull, refs de disponibilidade, retentativa e registro das falhas | MO-01, MO-02, MO-04, MO-05, MO-06 | `mhl test src/agents/raven` e E2E com git over HTTP e falhas injetadas |
| 5. Execução no Drogon | Catálogo, reserva atômica, materialização, compilação, execução, tentativas, timeout, simultaneidade e classificação | EX-01, EX-05, EX-06, EX-07, EX-08, EX-10, MO-03, IN-02 | `docker compose -f src/tests/e2e/compose.test.yml up -d --build && mhl test src/tests/e2e/execution.test.mh`, com um stack novo (`down -v` antes) |
| 6. Agendamento pelo SO (**removida** em 2026-12-06) | — (o Dracarys não agenda execuções; um agendador externo chama a API) | — (EX-03 e EX-04 removidos) | — |
| 7. Issues e A2A | Abertura de issue sem duplicidade, entregas pendentes e `RegisterIssue` | EX-09 | E2E |
| 8. Gendry | Parser da issue, reserva por ref, branch, IA CLI e API, validação pela API interna, push, `OpenPullRequest`, labels e recuperação | CO-01 a CO-10, MO-07, MO-08, IN-01 | E2E com o CLI simulado e a API simulada. Uma corrida de duas instâncias para CO-02. |
| 9. Samwell | Reserva do dia, seleção das automações legadas, avaliação, porte por IA para o Linux, verificação (compilação, testes e CA1416), branch de migração e `OpenPullRequest`, histórico | MI-01 a MI-09 | E2E com relógio, duas instâncias, reinício e merge do PR no FakeGitHub |
| 10. Empacotamento Linux | Dockerfile, compose de produção, modelos de variáveis, `verify.mh` e `package.mh` | IN-07, IN-08, IN-03 (Linux local) | `docker build` sem o argumento falha e cita `DRACARYS_DOTNET_SDK_VERSION`. Com SDK 10 e uma automação net10, a imagem compila e executa. `mhl run src/agents/operations/package.mh` gera o zip. |
| 11. Windows (escrito, sem homologação) | `install-windows.mh`, Drogon na sessão de desktop, automação Windows Forms de teste e modelos Windows | EX-02, IN-05 e IN-03 Windows ficam pendentes de host Windows | `mhl lint`. A homologação fica documentada. |
| 12. Observabilidade (proposta registrada em 2026-12-07, a tratar depois de forma geral, talvez com um modelo mais simples) | Contrato de eventos, `common/events.mh`, status por processo, instrumentação dos quatro agentes e da API, `operations/status.mh` (quem está fazendo o quê) e `operations/trace.mh` (o que foi feito), `/healthz` e healthchecks | OB-01 a OB-07 (a criar) | E2E `observability.test.mh` |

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
- sem agendamento (um agendador externo chama a API), com o Drogon contínuo e um processo de execução por comando;
- contrato da automação por arquivos;
- dublês de teste em C# como ferramental;
- compose com um serviço por processo a partir de uma única imagem.

As limitações do MHL vão para `doc/solicitacoes-mhl/`, no formato que a `solucao.md` exige (versão testada, passos, comportamento observado e esperado, critérios de aceite):
- conversão de fuso horário;
- `context.principal` vazio no A2A (confirmado na 3.0.0);
- controle do ambiente do processo filho;
- resultado por comando quando um item do `cmd.exec_all` estoura o timeout.

As quatro foram escritas na Fase 00 (F00-T16), e mais duas depois: um banco por processo no SQLite e mascaramento de segredos. As seis foram resolvidas no MHL 3.1.0 e no `mhl.data.sqlite` 1.0.1 e estão em `doc/solicitacoes-mhl/resolvidas/`. Depois vieram o mascaramento de valor em branco, resolvido no MHL 3.2.0, o cliente `mhl.a2a`, resolvido no `mhl.a2a` 1.1.0, o timeout do cliente `mhl.a2a`, resolvido no `mhl.a2a` 1.2.0, e a saída das skills servidas, resolvida no MHL 3.3.1. As dez estão resolvidas. O controle do que foi aberto e resolvido é o [`README.md`](../doc/solicitacoes-mhl/README.md) da pasta.

## Verificação de ponta a ponta (final)
1. `mhl lint src/agents` imprime `No problems found.`, e `mhl test src/agents` sai com 0.
2. `dotnet test src/Dracarys.slnx` passa (API e dublês).
3. `docker compose -f src/tests/e2e/compose.test.yml up -d --build` sobe o stack com FakeGitHub e FakeTargetApp, sempre depois de um `down -v`. Em seguida, `mhl test` roda cada suíte de cenários (EX, MO, CO, MI e IN) cobertos. O `sync.test.mh` roda à parte, só com o `fake-github` no ar, porque as falhas injetadas no FakeGitHub são globais e o `raven-sync` do stack as consumiria (ver o cabeçalho do `compose.test.yml`). A imagem é construída em `linux/amd64` para casar com o perfil `linux-dotnet8-x64` das fixtures.
4. O fluxo IN-01 é conferido à mão: execução que falha (layout alterado) → issue no FakeGitHub → PR #100 aberto pelo Raven → label Em revisão.
5. `docker build` sem `DRACARYS_DOTNET_SDK_VERSION` falha com a mensagem. `package.mh` gera `dracarys-<version>.zip`, e a verificação inicial (`verify.mh`) passa no stack local.
6. O relatório final lista os cenários pendentes e o motivo de cada um: Windows, tokens reais do GitHub e EC2.
