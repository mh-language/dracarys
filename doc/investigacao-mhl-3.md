# Investigação do MHL 3.0.0 para o Dracarys

Testes da [Fase 00](../specs/fase-00-testes-iniciais-mhl/spec.md). Cada item registra a pergunta, o programa de teste, o comando, a saída observada e a consequência para o [plano](../specs/plano.md). Os programas ficam em [`specs/fase-00-testes-iniciais-mhl/sondas/`](../specs/fase-00-testes-iniciais-mhl/sondas/), um diretório por tarefa. Para reproduzir, rode o comando indicado a partir do diretório do teste, com o estado e as saídas num diretório temporário (veja "Reprodução" no resumo).

As seis limitações que viraram [solicitações](solicitacoes-mhl/) foram resolvidas no MHL 3.1.0 e no `mhl.data.sqlite` 1.0.1; veja a [verificação do MHL 3.1.0](#verificação-do-mhl-310-e-do-mhldatasqlite-101). As solicitações 7 e 8, abertas depois dela, foram resolvidas no MHL 3.2.0 e no `mhl.a2a` 1.1.0; veja a [verificação do MHL 3.2.0](#verificação-do-mhl-320-e-do-mhla2a-110). A solicitação 10 foi resolvida no MHL 3.3.1; veja a [verificação do MHL 3.3.1](#verificação-do-mhl-331-solicitação-10). A solicitação 9 foi resolvida no `mhl.a2a` 1.2.0 e no MHL 3.3.0, e o projeto adotou o MHL 3.5.1; veja a [verificação do MHL 3.5.1](#verificação-do-mhl-351-e-do-mhla2a-120-solicitação-9).

Os arquivos e as saídas das sondas mantêm os nomes da época, em português. As consequências citam os nomes atuais do código, em inglês, conforme o [glossário](glossario.md).

## Resumo

| Teste | Premissa do plano | Resultado | Consequência |
|---|---|---|---|
| [T02](#f00-t02--partida-com-fail-no-on-session_start) | `fail` no `on session_start` impede a partida e o hook roda uma vez por execução do loop. | confirmada | nenhuma |
| [T03](#f00-t03--env-e-o-arquivo-env) | `env()` devolve `""` para ausente, e o `./.env` pode ser desligado. | confirmada | os agentes partem com `--env-file` vazio |
| [T04](#f00-t04--checkpoint) | `var`, `const`, `mem` e entradas vão em claro para o checkpoint; o estado do loop é pequeno. | confirmada | SIGTERM não roda `session_end`: recuperação na partida é obrigatória |
| [T05](#f00-t05--cmdexec-com-timeout-vindo-de-env) | O timeout de `cmd.exec` vem de env e mata a árvore. | confirmada | |
| [T05](#f00-t05--cmdexec-com-timeout-vindo-de-env) | Cada processo recebe só as credenciais que usa. | **refutada**: o filho herda todo o ambiente | risco aceito pelo usuário; [solicitação](solicitacoes-mhl/resolvidas/ambiente-do-processo-filho.md) |
| [T06](#f00-t06--cmdexec_all) | O `cmd.exec_all` executa um lote com timeout por comando e resultado por comando. | **refutada**: um timeout derruba o lote inteiro | timeout da tentativa por `timeout -k` na Fase 05; [solicitação](solicitacoes-mhl/resolvidas/timeout-no-exec-all.md) |
| [T07](#f00-t07--timeout-de-step) | O timeout de step pode vir de env. | não se aplica: só literal | daemons sem timeout de step |
| [T08](#f00-t08--extensão-mhldatasqlite-100) | A extensão SQLite 1.0.0 é fixada pelo sha256 `32c4499b…` e vendorizada no projeto. | **refutada**: hash de um build local; o lock vendorizado quebra no Linux | sha256 `6ed87fc2…`; extensão por `pin.json` + bundle nas Fases 01 e 10 |
| [T08](#f00-t08--extensão-mhldatasqlite-100) | WAL, `UPDATE … RETURNING`, coluna `JSON` e `json_each(?1)` funcionam. | confirmada | |
| [T09](#f00-t09--concorrência-no-sqlite) | Processos `mhl` e .NET gravam juntos em WAL, e a reserva entrega cada item uma vez. | confirmada | |
| [T10](#f00-t10--mhl-serve-a2a) | Envelope A2A, token, concorrência e SQLite no workflow servido. | confirmada | |
| [T10](#f00-t10--mhl-serve-a2a) | `context.principal` vazio. | confirmada a limitação | um servidor A2A por remetente; [solicitação](solicitacoes-mhl/resolvidas/principal-no-a2a.md) |
| [T11](#f00-t11--git-com-repositório-bare) | Reserva por ref com `--force-with-lease` tem um único vencedor; CAS; árvore vazia; `archive` + `tar`. | confirmada (local e HTTP) | GitHub real pendente (IN-06) |
| [T11](#f00-t11--git-com-repositório-bare) | O credential helper do agente entrega o token só ao `git`. | **refutada em parte**: helpers de sistema (`osxkeychain`, `manager`) também recebem e gravam o token | todo `git` remoto zera a lista de helpers antes do helper de env |
| [T12](#f00-t12--http) | `.json` em Problem Details; timeout de env; não-2xx como valor. | confirmada | cabeçalhos lidos pelo nome canônico do Go |
| [T13](#f00-t13--agentes-de-ia) | `agent` com `command`, `cwd` e `timeout` configuráveis; `claude -p` como não-root. | confirmada | falhas do Claude Code saem em stdout; edição real pendente de credencial |
| [T14](#f00-t14--fuso-horário) | O MHL não converte fusos; `date` e `pwsh` convertem. | confirmada a limitação | validar o fuso antes de usar; [solicitação](solicitacoes-mhl/resolvidas/fuso-horario.md) |
| [Lateral](#achado-lateral--mascaramento-de-segredos-no-log) | Segredos lidos por `env()` são mascarados no log. | confirmada para nomes com aparência de credencial e valores de 6 ou mais caracteres (corrigido em 2026-12-06) | credenciais próprias terminam em `_TOKEN`; [solicitação](solicitacoes-mhl/resolvidas/mascaramento-de-segredos.md) |

As premissas refutadas, três por inteiro e a do helper do T11 em parte, têm decisão aprovada pelo usuário em [`progresso.md`](../specs/progresso.md#bloqueios-e-decisões). O timeout por `timeout -k` (T06), a extensão por `pin.json` + bundle (T08) e o helper vazio antes do helper de env (T11) são contornos. A herança de ambiente (T05) ficou como risco aceito até o MHL oferecer controle de ambiente. A regra de nome `_TOKEN` do achado lateral também foi aprovada.

**Pendências.** Ficam para um host Windows (Fase 11): `--env-file NUL`, carregamento da extensão no Windows, `pwsh` com IDs IANA, a forma de limitar o tempo de uma automação sem o `timeout` do coreutils e a ausência do token no Gerenciador de Credenciais depois de um push. Ficam para credenciais reais: refs `refs/dracarys/…` no GitHub (IN-06) e a edição real pelo `claude -p`.

**Reprodução.**
- Os programas usam variáveis `SONDA_*` e rodam com `env -i PATH="$PATH" HOME="$HOME" … mhl run <arquivo> --env-file /dev/null --state-dir $TMP`, em que `TMP=$(mktemp -d)` fica fora do repositório. `SONDA_TRABALHO`, `SONDA_BANCO` e `SONDA_ESTADO` também apontam para `$TMP`.
- Os que usam SQLite precisam do bundle da extensão: `mhl extension bundle sondas/t08-sqlite/pin.json --out $TMP/bundle --target <so>/<arq>` e `MHL_BUNDLED_EXTENSIONS=$TMP/bundle`.
- Os projetos .NET compilam com `dotnet build <projeto> -c Release -o $TMP/<saida>`; o `obj/` criado no diretório do projeto é apagado ao fim.
- Os servidores usam as portas 18710 (A2A), 18720 (ponte git) e 18730 (HTTP) e são encerrados ao fim.
- O `git` por HTTP roda com a lista de helpers zerada (F00-T11), para não gravar o token no Keychain do macOS.

## Ambiente (F00-T01)

| Item | Valor |
|---|---|
| Runtime | `mhl 3.0.0` (`~/.mhl/bin/mhl`) |
| Host | macOS 26.6.2 (Darwin 25.6.0), arm64 |
| Docker | 29.9.3, servidor `linux/aarch64` |
| git | 2.51.1 |
| .NET SDKs | 9.0.306, 10.0.100, 11.0.100 |
| tar | bsdtar 3.5.3 |
| PowerShell | ausente no host (`pwsh` não instalado) |
| Data | 2026-12-05 |

## F00-T02 — Partida com `fail` no `on session_start`

**Pergunta.** Qual o código de saída e o canal da mensagem quando o hook `on session_start` chama `fail`? O hook dispara uma vez por execução ou a cada iteração de um `loop workflow`? Dispara de novo em `--resume`?

**Programas.** `t02-partida/partida.mh` (um `loop workflow … max 3` com `mem ciclos` e hook que valida `SONDA_OBRIGATORIA`) e `t02-partida/resume.mh` (um `workflow` de dois steps, em que o segundo falha quando `SONDA_FALHAR=1`).

**Comandos e saída observada.**
```text
$ env -i PATH="$PATH" HOME="$HOME" mhl run partida.mh --env-file /dev/null
exit=1
[stdout] session: 85322818…
         HOOK session_start
[stderr] mhl: Partida.session_start: Config.exigir: partida.mh:5:13: configuração inválida na partida: SONDA_OBRIGATORIA: ausente
(nenhum diretório .mhl criado)

$ env -i … SONDA_OBRIGATORIA=x mhl run partida.mh --env-file /dev/null
HOOK session_start            ← uma única vez
step: Ciclo / CICLO 1 … CICLO 3
loop "Partida" ran 3 iteration(s), stopped: max_iterations
exit=0

$ env -i … SONDA_FALHAR=1 mhl run resume.mh --env-file /dev/null
HOOK validou / PRIMEIRO / mhl: runtime: step "Segundo" failed: resume.mh:20:13: falha proposital   exit=1
$ env -i … mhl run resume.mh --resume --env-file /dev/null
HOOK validou                  ← o hook roda de novo no --resume
step: Segundo / SEGUNDO / resumed pipeline "Retomada"; skipped 1 completed step(s)   exit=0
```

**Conclusões.**
- `fail` no hook encerra com **código 1**, antes de qualquer step e sem gravar estado. A mensagem sai em **stderr**, no formato `mhl: <Workflow>.session_start: <Tool>.<método>: <arquivo>:<linha>:<col>: <mensagem>`. O `log()` vai para stdout.
- Em `loop workflow`, o hook dispara **uma vez por execução**, não a cada iteração. O `mem` acumula entre iterações. Ao atingir `max N`, a saída é 0 com `stopped: max_iterations`.
- O hook **roda de novo no `--resume`**.

**Consequência.** Confirma o plano: a validação de configuração fica no `on session_start` do loop de cada agente e em `validate.mh`. O código 1 não distingue o motivo, então o prefixo fixo é que identifica o erro de configuração. No código, em inglês, ele é `invalid configuration at startup:`.

## F00-T03 — `env()` e o arquivo `.env`

**Pergunta.** O `env()` distingue variável vazia de variável ausente? O `mhl run` carrega `./.env` por padrão, e como desligar isso? O que acontece com um `--env-file` inexistente?

**Programa.** `t03-env/env.mh` e `t03-env/vazio.env` (arquivo vazio).

**Comandos e saída observada.** O `./.env` é criado só para o teste e apagado depois.
```text
$ cd t03-env && printf 'SONDA_DOTENV=veio-do-dotenv\nSONDA_PRECEDENCIA=dotenv\n' > .env
$ env -i PATH="$PATH" HOME="$HOME" SONDA_VAZIA= SONDA_PRECEDENCIA=processo mhl run env.mh --state-dir $TMP
vazia=[] tipo=string
ausente=[] tipo=string
vazia_default=[d] ausente_default=[d]
do_dotenv=[veio-do-dotenv]        ← ./.env é carregado por padrão
precedencia=[processo]            ← o ambiente do processo vence o .env
$ … mhl run env.mh --env-file /dev/null --state-dir $TMP      → do_dotenv=[]   (nada do ./.env)
$ … mhl run env.mh --env-file vazio.env --state-dir $TMP      → do_dotenv=[]   (arquivo vazio também desliga)
$ … mhl run env.mh --env-file nao-existe.env --state-dir $TMP → mhl: env file: open nao-existe.env: no such file or directory   exit=1
$ rm .env
```

**Conclusões.**
- O `env()` **não distingue** variável vazia de ausente: ambas devolvem `""`, e `env(nome, padrão)` aplica o padrão nos dois casos.
- O `./.env` do diretório de trabalho é **carregado por padrão**, e o ambiente do processo tem precedência.
- `--env-file /dev/null` ou um **arquivo vazio** impedem o carregamento do `./.env`. O arquivo vazio é a forma portátil para o Windows.
- `--env-file` com caminho inexistente encerra com código 1.

**Consequência.** Confirma o plano. Variável vazia conta como ausente. Os agentes iniciam com `--env-file` apontando para um arquivo vazio, ou para o próprio arquivo de configuração do agente no Windows (Fase 11), e nunca dependem do `./.env` do diretório de trabalho.

## F00-T04 — Checkpoint

**Pergunta.** O que de `var`, `const`, `mem` e entradas vai para `.mhl/state`, e em claro? Quanto o estado cresce em 1000 iterações de um `loop workflow`? O que acontece com SIGTERM no meio de um step? O que faz `--state-dir`?

**Programas.** `t04-checkpoint/conteudo.mh` (entrada, `const`, `var` e `mem` com marcas; uma tool lê `SONDA_SEGREDO` com `env()`; o segundo step falha com `SONDA_FALHAR=1`), `t04-checkpoint/crescimento.mh` (loop `max 1000` que falha na iteração `SONDA_PARAR_EM`) e `t04-checkpoint/sinal.mh` (loop cuja segunda iteração espera em `time.sleep` ou em `cmd.exec(["sh","-c","sleep 31 & sleep 32"])`).

**Comandos e saída observada.**
```text
$ env -i … SONDA_SEGREDO=SEGREDO-NAO-DEVE-APARECER SONDA_FALHAR=1 mhl run conteudo.mh --env-file /dev/null --input marca_entrada=MARCA-ENTRADA
exit=1
.mhl/state/<sessão>/Conteudo.json (550 bytes, modo 0644):
  "variables": { "__last_step": "Primeiro", "__mem:marca_mem": "MARCA-MEM-ALTERADA",
                 "marca_const": "MARCA-CONST", "marca_entrada": "MARCA-ENTRADA", "marca_var": "MARCA-VAR-ALTERADA" }
  "ttl_seconds": 2592000, "definition_digest": "…", "runtime_version": "3.0.0", "state_schema": 3
$ grep -r SEGREDO-NAO-DEVE-APARECER .mhl   → nada
# falha já no primeiro step → nenhum arquivo de estado é gravado
# --resume bem-sucedido ou execução de sucesso → o .json da sessão é apagado; sobra só Conteudo.latest (33 bytes)

$ env -i … SONDA_PARAR_EM=10   mhl run crescimento.mh …  → loop-Crescimento.json com 360 bytes
$ env -i … SONDA_PARAR_EM=1000 mhl run crescimento.mh …  → loop-Crescimento.json com 363 bytes, "__mem:contador": 999
$ env -i … mhl run crescimento.mh …                      → exit 0; o loop-<nome>.json fica com terminal_reason "max_iterations"

$ mhl run sinal.mh … & kill -TERM <pid>   (também -INT)
exit=1, imediato
[stderr] mhl: runtime: step "Dorme": sinal.mh:18:17: context canceled
[stderr] (modo cmd) … cmd.exec ["sh" "-c" "sleep 31 & sleep 32"]: tools: command "sh" cancelled: context canceled
pgrep "sleep 3[12]" depois do sinal → nenhum (os dois filhos, inclusive o de segundo plano, morreram)
"HOOK session_end" não aparece; numa execução que chega a max 100, aparece
loop-Sinal.json fica com "__mem:ciclos": 1 (a iteração interrompida é descartada)

$ mhl run conteudo.mh --state-dir <dir> …   → estado em <dir>/.mhl/state; nada em ./.mhl
$ mhl run conteudo.mh --resume              (sem o --state-dir) → começa do zero, sem aviso, exit 0
$ mhl run conteudo.mh --resume --state-dir <dir> → "resumed pipeline …; skipped 1 completed step(s)"
```

**Conclusões.**
- `var`, `const`, `mem` e entradas vão **em claro** para o checkpoint, com permissão 0644. As constantes e variáveis locais de uma `tool` não vão. Isso confirma a regra do `AGENTS.md`: credencial só com `env()` dentro de `tool`.
- O checkpoint é gravado **depois de cada step concluído**. Um `workflow` concluído apaga o seu. Um `loop workflow` grava só o `mem` e o número da próxima iteração; o arquivo tem **tamanho constante** (cerca de 360 bytes) e fica no disco ao terminar. Cada `mhl run` sem `--resume` abre uma sessão nova, então cada reinício do daemon deixa um diretório pequeno em `.mhl/state`.
- O que um step escreve no `mem` antes de falhar se perde.
- SIGTERM e SIGINT **cancelam o step em curso**: saída 1 imediata, mensagem `context canceled` em stderr, e o `cmd.exec` em curso é morto **com a árvore de processos**. O hook `on session_end` **não** roda no cancelamento.
- `--state-dir <dir>` grava em `<dir>/.mhl/state`. O `--resume` precisa do mesmo `--state-dir`; sem checkpoint, o `--resume` começa do zero **sem aviso**.
- Achado lateral: `token.length()` passa no `mhl lint` e só falha na execução (`string value has no method "length"`). O certo é `size()`.

**Consequência.** Confirma o plano: daemons sem `--resume`, estado durável no SQLite, `--state-dir` próprio por agente. Acrescenta duas regras para as Fases 05, 08 e 09:
1. Um SIGTERM interrompe a iteração no meio. A recuperação de itens presos em estados intermediários, na partida, é obrigatória, e não pode depender do `on session_end`.
2. O `--state-dir` de cada agente acumula um diretório por reinício. O volume é pequeno; a limpeza fica como item de operação (Fase 10), sem mudança de desenho.

## F00-T05 — `cmd.exec` com `timeout:` vindo de `env()`

**Pergunta.** Ao estourar o timeout vindo de `env()`, o `cmd.exec` lança erro ou devolve valor? Mata a árvore de processos? O filho herda o ambiente? Há limite de stdout? O `cwd:` funciona?

**Programa.** `t05-cmd/cmd.mh`: uma tool chama `cmd.exec(argv, timeout: env("SONDA_TIMEOUT", "2s")[, cwd:])` dentro de `try` e registra valor ou erro.

**Comandos e saída observada.**
```text
$ env -i PATH="$PATH" HOME="$HOME" SONDA_HERDADA=valor-herdado mhl run cmd.mh --env-file /dev/null
timeout: ERRO cmd.exec ["sh" "-c" "sleep 31 & sleep 32"]: tools: command "sh" cancelled: context deadline exceeded
heranca: VALOR exit=0 stdout=[[valor-herdado]]
saida: VALOR exit=0 stdout_bytes=20000000
cwd: VALOR exit=0 stdout=[/usr]
cwd_inexistente: ERRO cmd.exec: cwd not found: /nao/existe
saida_nao_zero: VALOR exit=3 stderr=[falhou]
binario_inexistente: ERRO cmd.exec ["nao-existe-binario"]: tools: start "nao-existe-binario": exec: "nao-existe-binario": executable file not found in $PATH
exit=0, tempo total 2.7s; pgrep "sleep 3[12]" → nenhum

$ … mhl run cmd.mh --env-file herdada.env      (SONDA_HERDADA só no arquivo)
heranca: VALOR exit=0 stdout=[[veio-do-env-file]]
$ … SONDA_TIMEOUT=abc mhl run cmd.mh …
timeout: ERRO cmd.exec: timeout must be a duration (e.g. "30m"), got "abc"
$ /usr/bin/time -l … SONDA_BYTES=200000000 SONDA_TIMEOUT=60s mhl run cmd.mh …
saida: VALOR exit=0 stdout_bytes=200000000;  maximum resident set size 884260864
```

**Conclusões.**
- O timeout vindo de `env()` é aplicado. Ao estourar, o `cmd.exec` **lança** (`context deadline exceeded`) e mata a **árvore** de processos, inclusive os filhos em segundo plano. Saída diferente de zero volta como **valor**. Binário inexistente, `cwd` inexistente e timeout inválido **lançam**.
- O filho **herda todo o ambiente** do `mhl`, inclusive as variáveis carregadas por `--env-file`. O `cmd.exec` não tem parâmetro para limpar ou trocar o ambiente.
- **Não há limite** de stdout capturado: 200 MB voltaram inteiros, com cerca de 880 MB de memória residente.

**Consequência.** Muda o desenho em dois pontos, registrados em "Bloqueios e decisões":
1. **Credenciais herdadas.** A `solucao.md` pede que "cada integração recebe somente as credenciais que usa". Uma automação do Drogon, um build de código gerado por IA no Gendry ou no Samwell e o próprio CLI de IA veem o token do GitHub do agente. O contorno seria pôr `env -u <NOME> …` à frente do argv no Linux. **O usuário decidiu aceitar a herança como risco**, sem remoção. A limitação vira a solicitação `doc/solicitacoes-mhl/resolvidas/ambiente-do-processo-filho.md`; quando o MHL oferecer controle de ambiente, o wrapper passa a remover as credenciais.
2. **Saída sem limite.** A saída de automações, builds e CLIs de IA pode ser grande. O wrapper guarda no SQLite só um trecho final limitado (por exemplo, 64 KiB) de stdout e stderr, e o resultado da automação continua vindo pelo arquivo `--dracarys-resultado`.

## F00-T06 — `cmd.exec_all`

**Pergunta.** O timeout vale por comando ou para o lote? A ordem dos resultados é a de entrada? Há limite de paralelismo?

**Programa.** `t06-exec-all/exec-all.mh`.

**Comandos e saída observada.**
```text
$ env -i PATH="$PATH" HOME="$HOME" SONDA_TIMEOUT=3s mhl run exec-all.mh --env-file /dev/null
ordem: VALOR n=3 [0:exit=0 out=A] [1:exit=0 out=B] [2:exit=0 out=C]          ← A terminou por último
timeout_parcial: ERRO cmd.exec_all[1]: cmd.exec ["sh" "-c" "sleep 5; echo lento"]: tools: command "sh" cancelled: context deadline exceeded
                 (os resultados de "echo rapido" e "exit 4" se perdem)
paralelismo_40x1s:  40 resultados em ~1s
paralelismo_200x1s: 200 resultados em ~2s          ← … SONDA_COMANDOS=200 mhl run exec-all.mh …

# contorno com GNU coreutils (debian:bookworm-slim, timeout 9.1)
$ timeout -k 1s 2s sh -c "sleep 31 & sleep 32"; echo $?
124          ← vira valor; nenhum "sleep 31/32" sobrevive (o grupo de processos é morto)
$ timeout -k 0.2s 0.3s sh -c 'trap "" TERM; sleep 2'; echo $?
137          ← o processo ignorou o SIGTERM e foi morto após o -k
$ timeout 500ms true; echo $?
125          ← timeout: invalid time interval '500ms' (o GNU não aceita ms; usar 0.5s)
```

**Conclusões.**
- A ordem dos resultados é a de **entrada**.
- Não há limite prático de paralelismo: o lote inteiro roda de uma vez.
- Um único comando que estoura o timeout faz o `cmd.exec_all` **inteiro lançar**. Os resultados dos demais comandos do lote se perdem, inclusive os já concluídos.
- `spawn` só aceita `<Agent>.run(...)` (skill `mhl-workflows`), então não serve para rodar `cmd.exec` em paralelo com `try` por item.

**Consequência.** Muda o desenho da Fase 05 (execução no Drogon), registrado em "Bloqueios e decisões": o timeout da tentativa não pode ser o `timeout:` do `exec_all`. No Linux, cada automação roda como `timeout -k <carência> <timeout-da-tentativa> dotnet <dll> …`: o estouro volta como saída **124**, classificado como `TIMEOUT`. O `timeout:` do `exec_all` passa a ser só uma rede de segurança, maior que o da tentativa. Como o lote não limita o paralelismo, o Drogon continua formando lotes do tamanho da simultaneidade configurada. No Windows, a forma equivalente fica para a Fase 11.

## F00-T07 — Timeout de step

**Pergunta.** `step X timeout <expressão>` aceita um valor vindo de `env()`?

**Programas.** `t07-timeout-step/expressao.mh` e `t07-timeout-step/literal.mh`.

**Comandos e saída observada.**
```text
$ mhl lint expressao.mh
expressao.mh:3: error: unexpected token "env" (expected <duration>)
$ mhl run literal.mh --env-file /dev/null     (step timeout 1s com cmd.exec de 10s)
mhl: runtime: step "Lento" exceeded its timeout: step timeout exceeded
exit=1, tempo 1.0s; pgrep "sleep 3[12]" → nenhum
```

**Conclusões.** O timeout de step **só aceita literal**. Ao estourar, o step falha, a execução sai com 1 e o `cmd` em curso é morto com a árvore.

**Consequência.** Confirma o plano. Nos daemons, os limites ficam nas chamadas (`cmd.*` e `http.*`, com valor de env), porque um timeout de step derruba o loop inteiro. Steps de daemon não declaram `timeout`.

## F00-T08 — Extensão `mhl.data.sqlite` 1.0.0

**Pergunta.** A extensão instala pela URL com sha256? O `bundle` sai para `linux/arm64`, `linux/amd64` e `windows/amd64`? Os argumentos são variádicos ou array? `UPDATE … RETURNING` e `PRAGMA journal_mode=WAL` passam por `query`? A coluna `JSON` volta como objeto? `json_each(?1)` aceita uma lista?

**Programas.** `t08-sqlite/sqlite.mh` (esquema, argumentos, leitura, restrições), `t08-sqlite/teste.mh` (a mesma extensão sob `mhl test`) e `t08-sqlite/pin.json` (pin para o `bundle`).

**Comandos e saída observada.**
```text
$ mhl extension install '…/packages-v1.1.0/mhl-sql-sqlite.tar.gz#sha256=32c4499b…'     ← hash do plano
mhl: archive sha256 mismatch: got 6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf, expected 32c4499b…
# 32c4499b… é o hash da cópia local em ~/dev/mhl-lang/src/mhl-packages/dist/release/, um build "snapshot" (runtime "v2.4.0-3-g701d303-dirty").
# O SHA256SUMS e o release.json publicados na release packages-v1.1.0 (commit c11941d) dão 6ed87fc2… para mhl.data.sqlite 1.0.0.
$ mhl extension install '…/packages-v1.1.0/mhl-sql-sqlite.tar.gz#sha256=6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf'
sha256 verified / selected darwin/arm64 binary / installed mhl.data.sqlite 1.0.0 -> .mhl/extensions/mhl.data.sqlite
pinned in .mhl/extensions.lock      ← só o binário da plataforma do host é vendorizado

$ env -i … mhl run sqlite.mh --env-file /dev/null
execScript: 0
wal: [{"journal_mode":"wal"}]
busy_timeout: [{"timeout":5000}]
variadico: 1
array: ERRO Db.exec: sql-sqlite: statement expects 3 argument(s), got 1
linhas: [{"ativo":1,"automacao":"variadico","id":1,"parametros":{"data":"2026-12-03","lista":[1,2]}},{"ativo":0,…,"parametros":null},…]
tipo_json: object data=2026-12-03
json_each: [{"automacao":"variadico","id":1},{"automacao":"outra","id":2}]
returning: [{"automacao":"variadico","id":1,"status":"em_execucao"},{"automacao":"outra","id":2,"status":"em_execucao"}]
valor_nulo: [{"v":null}]
queryValue: 2 tipo=number
queryRow_vazio: null
duas_instrucoes: ERRO Db.query: sql-sqlite: Multiple statements provided
contagem_errada: ERRO Db.query: sql-sqlite: statement expects 2 argument(s), got 1
unique: ERRO Db.exec: sql-sqlite: UNIQUE constraint failed: comando.id
script_atomico: ERRO Db.execScript: sql-sqlite: UNIQUE constraint failed: comando.id
parcial_gravado: 0
# com SONDA_BANCO=<dir>/x/sonda.db → o arquivo e os diretórios são criados ali

$ env -i … mhl test teste.mh        → 4 passed, 0 failed — PASSED (banco real, sem mock)

$ mhl extension bundle pin.json --out <dir>/<alvo> --target linux/arm64 | linux/amd64 | windows/amd64 | darwin/arm64
bundled 1 extension(s) for linux/amd64 into …      (ELF x86-64 estático; PE32+ x86-64 no Windows)
# repetir: "… is up to date for linux/amd64"

# contêiner debian:bookworm-slim, usuário 1000, mhl 3.0.0 oficial (linux-arm64, sha256 572b5783… conferido)
# com o bundle montado em /opt/mhl/extensions, ao lado do binário:
mhl.data.sqlite  1.0.0  bundled  [data] ok
wal: [{"journal_mode":"wal"}] … executed 4 step(s)
# o mesmo, levando junto o .mhl/extensions.lock do projeto (binário darwin):
mhl.data.sqlite  1.0.0  project  [data] BROKEN   executable not found: …/mhl-sql-sqlite
mhl.data.sqlite  1.0.0  bundled  [data] shadowed by the project lock
mhl: runtime: step "Esquema" failed: … Db.execScript: no extension registered for kind "data"

# host, projeto sem .mhl/extensions, MHL_BUNDLED_EXTENSIONS=<bundle darwin-arm64>:
mhl extension list → bundled ok;  mhl test teste.mh → PASSED;  mhl lint → No problems found.
# sem nenhuma extensão: mhl lint → No problems found. (o lint não confere a extensão); mhl test → "no extension registered for kind \"data\""
```

**Conclusões.**
- O sha256 do plano (`32c4499b…`) estava **errado**: era o de um build local. O certo, da release publicada, é **`6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf`**.
- A instalação por URL vendoriza **só o binário da plataforma do host**, e o lock do projeto **tem precedência** sobre o bundle. Um projeto com o lock vendorizado no macOS quebra a extensão dentro do contêiner Linux.
- O `mhl extension bundle` gera os três alvos a partir de um `pin.json` (`{"extensions": {"<id>": "<url>#sha256=<hex>"}}`) e reconhece um bundle já atualizado. O bundle em `extensions/` ao lado do binário, ou apontado por `MHL_BUNDLED_EXTENSIONS`, é carregado por `mhl run`, `mhl test` e `mhl extension list`.
- Argumentos são **variádicos**: um array vira **um** argumento (texto JSON). A contagem precisa bater com o maior parâmetro usado. Assim, uma tool genérica não consegue repassar uma lista de argumentos; cada consulta fica escrita com seus argumentos.
- `PRAGMA journal_mode=WAL` e `UPDATE … RETURNING` funcionam por `query`. A coluna declarada `JSON` volta como objeto. Um array passado a `json_each(?1)` funciona como lista do `IN`. `busy_timeout` padrão é 5000 ms.
- Cada chamada aceita **uma** instrução. O `execScript` é atômico: a falha de uma instrução desfaz as anteriores.
- `path:` aceita `env(…, padrão)` e cria os diretórios na primeira escrita.
- O `mhl lint` não confere se a extensão está disponível.

**Consequência.** Muda a Fase 01 e a Fase 10, registrado em "Bloqueios e decisões":
1. Corrigir o sha256 em `plano.md` e nos specs para `6ed87fc2…`.
2. A extensão **não** é vendorizada em `src/agents/.mhl/extensions`. A fonte única é um `pin.json` versionado (`src/deployment/extensions.pin.json`). O desenvolvimento usa um bundle local por `MHL_BUNDLED_EXTENSIONS`, e a imagem Docker e o instalador Windows levam o bundle da plataforma ao lado do binário. O `.gitignore` e o `.dockerignore` excluem `.mhl/`.
3. Os testes das tools com banco usam um arquivo SQLite real em diretório temporário, apontado por variável de ambiente; não há mock da extensão.

## F00-T09 — Concorrência no SQLite

**Pergunta.** Dois processos `mhl` e um programa .NET com `Microsoft.Data.Sqlite` gravam no mesmo arquivo em WAL sem `SQLITE_BUSY` com o `busy_timeout_ms` padrão? A reserva por `UPDATE … RETURNING` entrega cada item a um único consumidor?

**Programas.** `t09-concorrencia/preparar.mh` (cria a fila com `SONDA_ITENS` itens, em WAL), `t09-concorrencia/consumidor.mh` (`loop workflow` que reserva um item por iteração com `UPDATE … RETURNING`, grava a entrega e para com `break` quando a fila esvazia), `t09-concorrencia/consumidor-dotnet/` (o mesmo consumidor em .NET 11 com `Microsoft.Data.Sqlite`, contando `SQLITE_BUSY`) e `t09-concorrencia/rodar.mh` (dispara os três juntos com `cmd.exec_all` e confere as entregas, `SONDA_RODADAS` vezes).

**Comandos e saída observada.**
```text
$ dotnet build consumidor-dotnet -c Release -o $TMP/dll
$ mhl extension bundle ../t08-sqlite/pin.json --out $TMP/bundle --target darwin/arm64
$ env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS=$TMP/bundle SONDA_BANCO=$TMP/fila.db SONDA_ESTADO=$TMP/estado \
      SONDA_DOTNET_DLL=$TMP/dll/consumidor-dotnet.dll SONDA_ITENS=100 mhl run rodar.mh --env-file /dev/null --state-dir $TMP
exit=0 stderr_busy=false stdout_fim=["Consumidor" stopped by break: fila vazia]
exit=0 stderr_busy=false stdout_fim=["Consumidor" stopped by break: fila vazia]
exit=0 stderr_busy=false stdout_fim=[dotnet: reservados=0 busy=0]
itens=100 entregas=100 distintos=100 pendentes=0 divergentes=0 por_consumidor=[{"consumidor":"mhl-a","n":35},{"consumidor":"mhl-b","n":65}]
OK: cada item entregue exatamente uma vez

# SONDA_ITENS=1000 (a distribuição por consumidor muda a cada execução)
itens=1000 entregas=1000 distintos=1000 pendentes=0 divergentes=0 por_consumidor=[{"consumidor":"dotnet","n":983},{"consumidor":"mhl-a","n":1},{"consumidor":"mhl-b","n":16}]

# SONDA_ITENS=100 SONDA_RODADAS=10
rodadas OK: 10/10; rodadas com SQLITE_BUSY: 0
OK: cada item entregue exatamente uma vez
distribuições (mhl-a/mhl-b/dotnet) variam por rodada, por exemplo 39/60/1, 55/45/0, 7/17/76, 13/13/74, 48/52/0
```

**Conclusões.**
- Com WAL e o `busy_timeout` padrão (5000 ms na extensão; 30 s de timeout de comando no `Microsoft.Data.Sqlite`), os três processos gravaram juntos **sem `SQLITE_BUSY`**.
- A reserva por um único `UPDATE … WHERE id IN (SELECT … LIMIT n) RETURNING …` entregou **cada item exatamente uma vez** em todas as rodadas, com os consumidores intercalando.
- Um consumidor `mhl` processa um item por iteração de loop, e cada iteração grava o checkpoint. O .NET é bem mais rápido no mesmo laço, o que não afeta o desenho: o Drogon reserva lotes, não um item por iteração.

**Consequência.** Confirma o plano: a reserva atômica do Drogon (Fase 05) e o acesso da API ao mesmo banco (Fase 02) funcionam em WAL sem coordenação extra.

## F00-T10 — `mhl serve a2a`

**Pergunta.** Qual o envelope exato de `message/send` e `tasks/get`? O servidor recusa chamadas sem token ou com token errado? As tarefas rodam em paralelo? Existe `--max-concurrent-runs`? Um workflow servido usa a extensão SQLite? O `context.principal` chega preenchido com `--principal-header`?

**Programas.** `t10-a2a/servidor/registrar.mh` (skill tipada `RegistrarIssue(req: Pedido): Resposta` que dorme `SONDA_DORMIR`, grava no SQLite com `ON CONFLICT … vezes = vezes + 1` e devolve `context.principal`) `t10-a2a/cliente.mh` (cliente em MHL com `http.post`, token lido com `env()` dentro da tool) e `t10-a2a/casos.mh` (os demais casos por `http.post`: chamada bloqueante, recusas, concorrência, `messageId` repetido e tarefa anterior a um reinício). Os comandos com `curl` abaixo mostram o envelope cru; o `casos.mh` reproduz os mesmos casos.

**Comandos e saída observada.**
```text
$ mhl serve a2a --help
Flags: --addr host:port   --token t (MHL_SERVE_TOKEN)   --principal-header h (MHL_SERVE_PRINCIPAL_HEADER; requires --token)
# não há --state-dir, --max-concurrent-runs nem --drain-timeout no transporte A2A

$ env -i … MHL_BUNDLED_EXTENSIONS=<bundle> SONDA_BANCO=$TMP/raven.db MHL_SERVE_TOKEN=token-certo \
      mhl serve a2a --addr 127.0.0.1:18710 --principal-header X-Dracarys-Remetente servidor
mhl serve a2a: 1 skill(s) from servidor on http://127.0.0.1:18710/

# GET /.well-known/agent-card.json (sem token) → 200
"protocolVersion": "0.2", "preferredTransport": "JSONRPC",
"skills": [{"id": "RegistrarIssue", "description": "Registra uma issue aberta pelo Drogon. Pass inputs as message.metadata.input.",
            "metadata": {"inputSchema": {…"required": ["issue","notificacao_id"], "additionalProperties": false}, "outputSchema": {…}}}]

# pedido
POST / com Authorization: Bearer token-certo e X-Dracarys-Remetente: drogon
{"jsonrpc":"2.0","id":"req-1","method":"message/send","params":{"message":{"role":"user","messageId":"msg-1",
 "parts":[{"kind":"text","text":"RegistrarIssue"}],"metadata":{"skill":"RegistrarIssue","input":{"notificacao_id":"n-1","issue":42}}}}}
# resposta imediata (HTTP 200, 0,5 ms), com o workflow ainda rodando
{"jsonrpc":"2.0","id":"req-1","result":{"contextId":"74e3…","id":"74e3…","kind":"task","status":{"state":"submitted","timestamp":"…"}}}

# tasks/get
{"jsonrpc":"2.0","id":"get-1","method":"tasks/get","params":{"id":"74e3…"}}
→ {"result":{"artifacts":[{"artifactId":"result","name":"result","parts":[{"kind":"text",
   "text":"{\n  \"fim\": …,\n  \"notificacao_id\": \"n-1\",\n  \"principal\": \"\",\n  \"situacao\": \"registrada\"\n}"}]}],
   "contextId":"74e3…","id":"74e3…","kind":"task","status":{"state":"completed","timestamp":"…"}}}

# params.configuration.blocking = true → a mesma resposta já com artifacts e "completed", na própria chamada
# token errado ou ausente (message/send e tasks/get) → HTTP 401, corpo "unauthorized"
# principal: vazio com MHL_SERVE_PRINCIPAL_HEADER e também com a flag --principal-header

# três message/send seguidos com SONDA_DORMIR=3s (o terceiro repete messageId e notificacao_id do primeiro)
completed inicio=23:18:34Z fim=23:18:37Z  (conc-a)
completed inicio=23:18:34Z fim=23:18:37Z  (conc-b)
completed inicio=23:18:34Z fim=23:18:37Z  (conc-a de novo)
sqlite: conc-a|1|2   conc-b|2|1          ← o messageId repetido rodou o workflow de novo

# skill inexistente → {"error":{"code":-32602,"message":"unknown skill \"Inexistente\""}}
# campo não declarado → {"error":{"code":-32602,"message":"invalid inputs for \"RegistrarIssue\": undeclared input \"extra\" (declared: …)"}}
# tipo inválido ("issue":"quarenta") → aceita como "submitted"; tasks/get → state "failed",
#   status.message.parts[0].text = "input \"issue\": \"quarenta\" is not a valid number"
# reinício do servidor → tasks/get do id anterior: {"error":{"code":-32001,"message":"task \"33379f…\" not found"}}

# o mesmo pelo casos.mh, com o servidor iniciado com SONDA_DORMIR=3s e SONDA_BANCO=$TMP/raven.db
$ env -i … MHL_BUNDLED_EXTENSIONS=$TMP/bundle SONDA_BANCO=$TMP/raven.db SONDA_A2A_URL=http://127.0.0.1:18710/ \
      SONDA_A2A_TOKEN=token-certo SONDA_TOKEN_ERRADO=errado mhl run casos.mh --env-file /dev/null --state-dir $TMP
bloqueante: status=200 estado=completed situacao=registrada
skill_inexistente: {"code":-32602,"message":"unknown skill \"Inexistente\""}
campo_extra: {"code":-32602,"message":"invalid inputs for \"RegistrarIssue\": undeclared input \"extra\" (declared: …)"}
tipo_invalido: envio=submitted final=failed mensagem=input "issue": "quarenta" is not a valid number
tarefa_desconhecida: {"code":-32001,"message":"task \"nao-existe-…\" not found"}
tasks_get_sem_token: status=401 corpo=unauthorized; com_valor_[REDACTED]: status=401
# o rótulo é "com_valor_errado": o texto "errado" é o valor de SONDA_TOKEN_ERRADO e sai mascarado (achado lateral)
concorrencia: completed <chave> inicio=…:07Z fim=…:10Z      (as três tarefas de 3 s, sobrepostas)
concorrencia: completed <chave>-b inicio=…:07Z fim=…:10Z
concorrencia: completed <chave> inicio=…:07Z fim=…:10Z
mesmo_messageId: vezes=2
exit=0
# reinício: criar uma tarefa (cliente.mh), reiniciar o servidor e rodar casos.mh com SONDA_TAREFA_ANTIGA=<id>
tarefa_antes_do_reinicio: {"code":-32001,"message":"task \"79a6…\" not found"}

$ env -i … SONDA_A2A_URL=http://127.0.0.1:18710/ SONDA_A2A_TOKEN=token-certo mhl run cliente.mh --env-file /dev/null --state-dir $TMP
envio: status=200 ok=true corpo={…"status":{"state":"submitted",…}}
estado=completed tentativas=1        (servidor sem SONDA_DORMIR; com SONDA_DORMIR=3s, ~15 consultas)
resultado: situacao=registrada notificacao_id=cli-1 principal=[]
exit=0
$ … SONDA_A2A_TOKEN=errado mhl run cliente.mh …
envio: status=401 ok=false corpo=unauthorized
mhl: runtime: step "Enviar" failed: cliente.mh:42:13: envio recusado: HTTP 401     exit=1
$ grep -r token-certo $TMP/.mhl → nada
```

**Fonte do `context.principal` vazio.** Em `src/mhl-runtime/internal/a2aserver/server.go:209`, o servidor chama `if _, ok := s.guard.check(w, r); !ok`. O `guard.check` (`security.go:53-68`) devolve o principal lido do cabeçalho, mas o valor é descartado e não chega ao `execsvc` (`Principal`, `execsvc.go:110`).

**Conclusões.**
- O envelope é o da `doc/comunicacao-a2a.md`: `params.message.metadata.skill` e `metadata.input`, e o resultado em texto JSON em `artifacts[0].parts[0].text`. O `message/send` responde **na hora** com `submitted`; com `configuration.blocking: true`, responde ao concluir.
- Token errado ou ausente: **HTTP 401** com corpo `unauthorized`, como valor no `http.post`. O Agent Card é público.
- As tarefas rodam **em paralelo**, sem limite configurável no A2A.
- O servidor **não deduplica** por `messageId`: repetir o envio roda o workflow de novo. A idempotência fica na skill, pela chave da notificação no SQLite.
- Skill inexistente e campo não declarado são recusados na hora (`-32602`). Tipo inválido vira tarefa `failed` com a mensagem em `status.message`.
- As tarefas vivem só na memória do processo: depois de um reinício, `tasks/get` devolve `-32001`.
- O workflow servido usa a extensão SQLite normalmente.
- **`context.principal` continua vazio** no MHL 3.0.0, com a flag ou com a variável.

**Consequência.** Confirma o plano: um `mhl serve a2a` por remetente, cada um com o seu token (`MHL_SERVE_TOKEN`, fora do argv) e só a skill daquele remetente; entrega pendente com reenvio pelo mesmo identificador; idempotência pela chave no SQLite do Raven. Ajustes de detalhe para a Fase 07:
1. O cliente trata `401` como erro de configuração (não reenvia sem fim), `-32602` e `failed` como recusa definitiva, e `-32001` como "reenviar".
2. Como não há limite de concorrência, as skills do Raven precisam ser seguras sob execução simultânea; o `ON CONFLICT` no SQLite cobre isso.
3. A limitação do principal vira a solicitação `doc/solicitacoes-mhl/resolvidas/principal-no-a2a.md`.

## F00-T11 — git com repositório bare

**Pergunta.** Duas criações simultâneas da mesma ref com `git push --force-with-lease=<ref>: origin <sha>:<ref>` têm exatamente um vencedor? O compare-and-swap com `--force-with-lease=<ref>:<sha-antigo>` funciona, também para apagar? `commit-tree` da árvore vazia com mensagem JSON funciona? Refs fora de `refs/heads` e `refs/tags` sobem? `git archive` + `tar -xf` extrai um subdiretório? E tudo isso por HTTP, com `git http-backend`?

**Programas.** `t11-git/origem.mh` (cria o repositório bare com `automacoes/extrair-pedidos/` e `automacoes/outra/`), `t11-git/git.mh` (corrida, CAS, leitura da reserva, `archive` + `tar`) e `t11-git/ponte-http/` (ponte CGI mínima em C# para o `git http-backend`, com Basic auth `x-access-token:<token>`).

**Comandos e saída observada.**
```text
# W = diretório de trabalho absoluto
$ env -i PATH="$PATH" HOME="$HOME" SONDA_TRABALHO=$W mhl run origem.mh --env-file /dev/null --state-dir $W

# 1) origem local (caminho do repositório bare)
$ env -i … SONDA_TRABALHO=$W SONDA_ORIGEM=$W/origem.git SONDA_RODADAS=20 mhl run git.mh --env-file /dev/null --state-dir $W
arvore_vazia: 4b825dc642cb6eb9a060e54bf8d69288fbee4904          ← git mktree sem stdin
rodada 1: a exit=0 b exit=1
rodada 1: a stdout=[*  d760b68…:refs/dracarys/reservas/issue-… [new reference]]
rodada 1: b stdout=[!  9131fab…:refs/dracarys/reservas/issue-… [remote rejected] (reference already exists)]
corrida: 20/20 rodadas com exatamente um vencedor coerente com o remoto
cas_esperado_atual: exit=0
cas_esperado_velho: exit=1 stdout=[!  701976d…:refs/dracarys/reservas/issue-cas-… [rejected] (stale info)]
mensagem_remota: {"estado":"assumida","instancia":"b"}
arvore_do_commit: 4b825dc642cb6eb9a060e54bf8d69288fbee4904
apagar_com_esperado_velho: exit=1
apagar_com_esperado_atual: exit=0 remoto=[]
rev_parse_mhl: 24e4246 rev_parse_cmd: 24e424608d48902d03756abfddc58d679f2fbe4f
arquivo: export/automacoes/extrair-pedidos/Program.cs export/automacoes/extrair-pedidos/dracarys.json
exit=0 (2,2 s)

# 2) por HTTP: dotnet $TMP/ponte/ponte-http.dll (PONTE_RAIZ=$W PONTE_TOKEN=token-git-certo, porta 18720)
#    credencial por credential helper vindo do ambiente, sem token no argv nem na URL.
#    O primeiro helper, vazio, zera a lista herdada da configuração de sistema (aqui, osxkeychain):
$ AJUDANTE='!f() { echo username=x-access-token; echo "password=$SONDA_GIT_TOKEN"; }; f'
$ ISOLADO=(GIT_TERMINAL_PROMPT=0 GIT_CONFIG_COUNT=2 GIT_CONFIG_KEY_0=credential.helper GIT_CONFIG_VALUE_0= \
           GIT_CONFIG_KEY_1=credential.helper "GIT_CONFIG_VALUE_1=$AJUDANTE")
#    array, expandido com aspas: como string, o bash divide o helper nos espaços e o zsh
#    passa tudo como uma variável só, sem GIT_CONFIG_COUNT (o que volta a usar o osxkeychain)
$ env -i PATH="$PATH" HOME="$HOME" "${ISOLADO[@]}" SONDA_GIT_TOKEN=token-git-certo SONDA_TRABALHO=$W \
      SONDA_ORIGEM=http://127.0.0.1:18720/origem.git SONDA_RODADAS=20 mhl run git.mh --env-file /dev/null --state-dir $W
corrida: 20/20 rodadas com exatamente um vencedor coerente com o remoto
cas_esperado_velho: … [rejected] (stale info) ; apagar_com_esperado_atual: exit=0 remoto=[]
mensagem_remota: {"estado":"assumida","instancia":"b"}
arquivo: export/automacoes/extrair-pedidos/Program.cs export/automacoes/extrair-pedidos/dracarys.json
exit=0 (5,4 s)
$ env -i PATH="$PATH" HOME="$HOME" "${ISOLADO[@]}" SONDA_GIT_TOKEN=errado git ls-remote http://127.0.0.1:18720/origem.git
fatal: Authentication failed for 'http://127.0.0.1:18720/origem.git/'      exit=128
$ security find-internet-password -s 127.0.0.1 -P 18720 → exit 44 (nada no Keychain)
$ grep -r token-git-certo <clones> <origem> → nada;  git remote -v → http://127.0.0.1:18720/origem.git

# sem o helper vazio (só GIT_CONFIG_COUNT=1 com o AJUDANTE), a configuração de sistema continua valendo:
$ git config --show-origin --get-all credential.helper → file:/opt/local/etc/gitconfig  osxkeychain
$ … SONDA_GIT_TOKEN=token-git-certo git ls-remote … → exit 0
$ security find-internet-password -s 127.0.0.1 -P 18720 → exit 0   ← o token foi gravado no Keychain
$ … SONDA_GIT_TOKEN=errado git ls-remote … → exit 0, lista as refs   ← autenticou pelo token guardado
$ security delete-internet-password -s 127.0.0.1 -P 18720            (limpeza)
# a primeira execução deste teste usou GIT_CONFIG_NOSYSTEM=1 e GIT_CONFIG_GLOBAL=/dev/null, que também isolam;
# a auditoria da fase reproduziu sem eles e encontrou o token no Keychain.
```

**Conclusões.**
- A criação com `--force-with-lease=<ref>:` (esperado: ausente) teve **exatamente um vencedor em 20 de 20 rodadas**, localmente e por HTTP. O perdedor sai com 1 e `[remote rejected] (reference already exists)` ou `[rejected] (stale info)`; `--porcelain` deixa o motivo legível em stdout.
- O CAS com `--force-with-lease=<ref>:<sha-esperado>` troca e apaga a ref só quando o esperado é o atual.
- `git mktree` sem stdin devolve a árvore vazia (`4b825dc…`), e o `commit-tree` com mensagem JSON sobe sem problema. A mensagem volta com `git fetch origin <ref>` + `git log -1 --format=%B FETCH_HEAD`.
- Refs em `refs/dracarys/…` sobem e são listadas por `ls-remote`.
- `git archive --format=tar -o <arq> <sha> <subdir>` + `tar -xf` extrai só o subdiretório pedido.
- `git.rev_parse` do MHL devolve o hash **curto**; o completo vem de `git rev-parse` por `cmd.exec`.
- Credential helper definido por `GIT_CONFIG_*` no ambiente autentica sem token no argv, na URL ou no `.git/config`.
- O git consulta **todos** os helpers configurados, inclusive os de sistema e globais, e entrega a credencial aprovada a cada um. Com `osxkeychain` (macOS) ou `manager` (Git for Windows) no nível de sistema, o token vai parar no cofre de credenciais do sistema e passa a autenticar mesmo com outro token no ambiente; isso também mascararia a rotação de um token. Um `credential.helper` vazio antes do helper de env zera a lista e evita isso.

**Consequência.** Confirma o plano para `reservations.mh`, `versions.mh` e a materialização por `git archive` + `tar`. Duas precisões:
1. A credencial do git vai por um helper que lê a variável do token, precedido de um helper vazio que zera a lista herdada: `git -c credential.helper= -c credential.helper=<helper>` ou o equivalente em `GIT_CONFIG_COUNT/KEY/VALUE`. O argv leva só o nome da variável. Vale para todo comando `git` com remoto: clone, fetch, pull, push e ls-remote. Como o filho herda todo o ambiente (F00-T05, risco aceito), a variável do token também chega aos demais processos do agente.
2. A ponte CGI de `t11-git/ponte-http/` é o núcleo do git smart-HTTP do `FakeGitHub` (Fase 03).

**Pendência.** O comportamento em um repositório real do GitHub (refs `refs/dracarys/…` aceitas e a mesma atomicidade) só pode ser conferido com tokens reais (IN-06).

## F00-T12 — `http.*`

**Pergunta.** O `.json` funciona numa resposta `application/problem+json`? Como vêm os nomes dos cabeçalhos da resposta? O `timeout:` vindo de `env()` é aplicado? Erro de transporte lança e status não-2xx volta como valor?

**Programas.** `t12-http/servidor-http/` (Minimal API em C#: 409 Problem Details com `codigo`, 201 com `Location`, resposta lenta, texto, JSON inválido, redirecionamento, 204 e 404) e `t12-http/http.mh`.

**Comandos e saída observada.**
```text
$ dotnet build servidor-http -c Release -o $TMP/servidor-http && dotnet $TMP/servidor-http/servidor-http.dll --urls http://127.0.0.1:18730
$ env -i PATH="$PATH" HOME="$HOME" SONDA_URL=http://127.0.0.1:18730 SONDA_TIMEOUT=1s mhl run http.mh --env-file /dev/null
problem_json: status=409 ok=false json_tipo=object json={"codigo":"CONFLITO_IDEMPOTENCIA","status":409,"title":"Conflito de idempotência","type":"…"}
problem_json: headers={"Content-Type":"application/problem+json","Date":"…","Server":"Kestrel"}
criado: status=201 headers={"Content-Type":"application/json; charset=utf-8",…,"Location":"/comandos/123",…,"X-Dracarys-Teste":"Valor"}
criado: Location=[/comandos/123] location=[<ausente>]
criado: X-Dracarys-Teste=[Valor] x-dracarys-teste=[<ausente>]
texto: status=200 ok=true json_tipo=null corpo=[só texto]
json_invalido: status=200 ok=true json_tipo=null corpo=[{nao e json]
redireciona: status=200 ok=true corpo=[só texto]          ← segue o redirecionamento por padrão
vazio: status=204 ok=true json_tipo=null corpo=[]
nao_encontrado: status=404 ok=false json_tipo=null corpo=[]
lento_dentro: status=200 ok=true json={"ms":200}
lento_fora: ERRO http.get "…/lento?ms=3000": Get "…": context deadline exceeded
conexao_recusada: ERRO http.get "http://127.0.0.1:9/nada": … connect: connection refused
dns: ERRO http.get "http://host-inexistente.invalid/": … lookup host-inexistente.invalid: no such host
exit=0
```

**Conclusões.**
- `.json` interpreta `application/problem+json`: o `codigo` dos Problem Details fica acessível. Corpo que não é JSON dá `json` nulo, sem erro.
- Os nomes de cabeçalho vêm na **forma canônica do Go** (`Location`, `Content-Type`, `X-Dracarys-Teste`), e `headers.get(nome)` **diferencia maiúsculas**. Um cabeçalho como `X-GitHub-Request-Id` chega como `X-Github-Request-Id`, e `X-RateLimit-Remaining` como `X-Ratelimit-Remaining`.
- O `timeout:` vindo de `env()` é aplicado; ao estourar, **lança** (`context deadline exceeded`).
- Status não-2xx volta como **valor** (`ok=false`); conexão recusada e DNS **lançam**.
- Redirecionamentos são seguidos por padrão.

**Consequência.** Confirma o plano. Regra para `common/github.mh` e `common/a2a.mh` (Fases 04, 07, 08 e 09): ler cabeçalhos pelo nome canônico do Go, por uma função única que normaliza, e distinguir três desfechos: resposta 2xx, resposta de erro (valor, com o `code` do Problem Details quando houver) e falha de transporte (exceção, que conta como "tentar de novo").

## F00-T13 — Agentes de IA

**Pergunta.** Um `agent` aceita `command:` vindo de `env()`, `cwd` vindo de um input e `timeout:` vindo de `env()`? O `claude -p` roda num contêiner Linux como usuário não-root, com `--permission-mode acceptEdits`? Quais são os argumentos não interativos equivalentes de `codex exec` e `copilot -p`?

**Programas.** `t13-ia/ia.mh` (agent `Corretor` com `engine: "cli/claude-code"`, `command: env("SONDA_IA_COMANDO", "claude")`, `cwd: repo`, `timeout: env("SONDA_IA_TIMEOUT", "5s")`) e `t13-ia/cli-simulado.sh` (CLI simulado que grava `editado.txt` no diretório atual e ecoa o argv).

**Comandos e saída observada.**
```text
$ env -i … SONDA_IA_COMANDO=$PWD/cli-simulado.sh SONDA_HERDADA=herdou mhl run ia.mh --env-file /dev/null --input repo=$R
resposta: cwd=$R prompt=corrija o arquivo herdada=[herdou] argv=-p corrija o arquivo --permission-mode acceptEdits --output-format text
arquivo: editado por cli simulado
$ … SONDA_IA_TIMEOUT=1s SONDA_IA_DORMIR=3 mhl run ia.mh …   → ERRO agent "Corretor" timeout after 1s   (1,0 s)
$ … SONDA_IA_TIMEOUT=abc …                                   → ERRO agent "Corretor": timeout must be a duration (e.g. "30m"), got "abc"
$ … --input repo=/nao/existe                                 → ERRO agent "Corretor": cwd not found: /nao/existe

# contêiner node:22-bookworm-slim, @anthropic-ai/claude-code instalado com npm -g, executado como node (uid 1000)
$ claude --version                                          → 2.1.337 (Claude Code)
$ claude -p "…" --permission-mode acceptEdits --output-format text          (sem credencial)
exit=1 stdout=[Not logged in · Please run /login] stderr=[]
$ ANTHROPIC_API_KEY=sk-ant-invalida claude -p "…" --permission-mode acceptEdits --output-format text
exit=1 stdout=[Invalid API key · Fix external API key] stderr=[]

# host: codex-cli 0.174.0 (codex exec --help) e GitHub Copilot CLI 1.0.110 (copilot --help)
```

**Conclusões.**
- `command:`, `timeout:` (com validação do formato) e `cwd:` por input funcionam. O timeout encerra o grupo de processos do CLI. O CLI **herda o ambiente** do `mhl`, como no `cmd.exec`.
- O `claude -p` inicia como **não-root** no contêiner, e a falha de autenticação sai com código 1 e a mensagem em **stdout**, não em stderr. A edição real não foi exercitada: não havia credencial de teste, e o spec admite conferir só a partida.
- Argumentos não interativos equivalentes, com o diretório de trabalho como `cwd`:

| CLI | Comando | Credencial (ambiente) |
|---|---|---|
| Claude Code | `claude -p "<prompt>" --permission-mode acceptEdits --output-format text` | `ANTHROPIC_API_KEY` |
| Codex | `codex exec --sandbox workspace-write --ephemeral -o <arquivo-resposta> "<prompt>"` (`-C <dir>` se não usar `cwd`; `--skip-git-repo-check` fora de um repositório git) | `CODEX_API_KEY` |
| Copilot | `copilot -p "<prompt>" --allow-all-tools --no-ask-user -s` (o acesso a arquivos fica restrito ao `cwd`, sem `--allow-all-paths`) | `COPILOT_GITHUB_TOKEN` |

**Consequência.** Confirma o plano para `common/ai.mh` (Fase 08). Três precisões:
1. O módulo trata saída diferente de zero como falha da IA e lê a causa no **stdout** (`partial stdout:` do erro do agente), porque o Claude Code escreve ali as falhas de autenticação.
2. O CLI de IA herda o ambiente do Gendry, inclusive o token do GitHub. É o risco aceito no F00-T05; se for preciso isolar, o agente pode rodar com `command: "env"` e `args: ["-u", <NOME>, …, "claude", "-p", "${prompt}", …]`.
3. Deixar `"timeout"` fora de `retry_on` e usar `retry: { max_attempts: 1 }`: as tentativas por issue ficam no SQLite, como o plano já prevê.

**Pendência.** A edição real de um arquivo pelo `claude -p` com `acceptEdits`, como não-root, fica para a homologação com credencial de teste (Fase 08 ou IN-06).

## F00-T14 — Fuso horário

**Pergunta.** O `time.*` converte um instante para um fuso IANA? As alternativas `TZ=<fuso> date` (GNU no contêiner, BSD no macOS) e `pwsh` com `TimeZoneInfo` convertem `2026-12-03T13:00:00Z` para `10:00` em `America/Sao_Paulo`?

**Programas.** `t14-fuso/fuso.mh` (tenta `time.format` e `time.parse`; converte por `date` com `TZ`, escolhendo a sintaxe BSD ou GNU por `os.platform()`) e `t14-fuso/fuso-pwsh.mh` (converte chamando `pwsh` 7 a partir do MHL, a forma prevista para o Windows, com o fuso validado por regex antes de entrar no `-Command`).

**Comandos e saída observada.**
```text
$ env -i PATH="$PATH" HOME="$HOME" mhl run fuso.mh --env-file /dev/null          (e também com TZ=America/Sao_Paulo)
now: 2026-12-05T23:24:11Z
format_HHmm: 13:00                                    ← UTC, mesmo com TZ=America/Sao_Paulo no ambiente
format_go_MST: 2026-12-03 13:00 12ST +0000            ← o token "M" dos layouts do MHL corrompe "MST"
format_fuso_no_layout: PM0ericpm/Spmo_Ppmulo
parse_com_offset: 2026-12-03T13:00:00Z               ← o deslocamento é aplicado e o resultado volta em UTC
diff_utc_vs_offset: 0
sao_paulo: 2026-12-03 10:00 -0300                     ← TZ=America/Sao_Paulo date -r <época>   (BSD, macOS)
nova_york: 2026-12-03 08:00 -0500
nova_york_verao: 2026-07-03 09:00 -0400
fuso_invalido: 2026-12-03 13:00 +0000                 ← fuso inexistente: cai em UTC, sem erro

# debian:bookworm-slim (GNU coreutils 9.1; /usr/share/zoneinfo presente na imagem)
$ TZ=America/Sao_Paulo date -d @1796302800 "+%Y-%m-%d %H:%M %z %Z"   → 2026-12-03 10:00 -0300 -03
$ TZ=America/Nao_Existe date -d @1796302800 …                          → 2026-12-03 13:00 +0000 America   (sem erro)

# mcr.microsoft.com/powershell (pwsh 7.4.2)
sem tzdata: [TimeZoneInfo]::FindSystemTimeZoneById("America/Sao_Paulo") → TimeZoneNotFoundException
com tzdata: ConvertTimeBySystemTimeZoneId([DateTimeOffset]::Parse("2026-12-03T13:00:00Z"), …)
  America/Sao_Paulo: 2026-12-03 10:00 -03:00
  America/New_York: 2026-12-03 08:00 -05:00
  E. South America Standard Time: 2026-12-03 10:00 -03:00
  America/Nao_Existe: ERRO TimeZoneNotFoundException

# o mesmo a partir do MHL: mcr.microsoft.com/powershell com tzdata e o mhl 3.0.0 oficial linux-arm64 montado em /opt/mhl
$ docker run --rm -v <mhl>:/opt/mhl/mhl:ro -v $PWD:/sonda:ro mcr.microsoft.com/powershell:latest sh -c \
    'apt-get update -qq && apt-get install -y -qq tzdata; cd /tmp && /opt/mhl/mhl run /sonda/fuso-pwsh.mh --env-file /dev/null --state-dir /tmp'
sao_paulo: 2026-12-03 10:00 -03:00
nova_york: 2026-12-03 08:00 -05:00
nova_york_verao: 2026-07-03 09:00 -04:00
id_windows: 2026-12-03 10:00 -03:00
fuso_invalido: ERRO pwsh exit 1: <ESC>[31;1mMethodInvocationException: … "The time zone ID 'America/Nao_Existe' was not found on the local computer."
injecao: ERRO fuso com caracteres inválidos
```

**Conclusões.**
- O `time.*` do MHL 3.0.0 **não converte fusos**: `time.now()` e `time.format` trabalham em UTC, ignoram `TZ`, e `time.parse` normaliza o deslocamento para UTC. Não há função nem parâmetro de fuso. A limitação está confirmada.
- `date` com `TZ` converte corretamente, inclusive horário de verão, mas **um fuso inválido cai em UTC sem erro**, tanto no GNU quanto no BSD.
- `pwsh` 7 converte IDs IANA e IDs do Windows e **lança** para fuso inválido, desde que o sistema tenha a base de fusos (`tzdata` no Linux; ICU no Windows 10 1903 ou posterior). O Windows PowerShell 5.1 (.NET Framework) aceita só IDs do Windows; não foi testado.
- Os layouts do `time.format` misturam tokens próprios (`yyyy`, `HH`, `mm`) com os do Go, e `MST` sai corrompido.

**Consequência.** Confirma o plano para `common/clock.mh` (Fase 06), com três regras:
1. O fuso é validado por regex antes de entrar no `-Command` do `pwsh` (o texto do comando é interpretado). O stderr do `pwsh` vem com códigos de cor ANSI; o `clock.mh` usa `$PSStyle.OutputRendering = 'PlainText'` ou remove os códigos antes de registrar a mensagem.
2. A validação da configuração confere o fuso antes de usá-lo: no Linux, pela existência de `/usr/share/zoneinfo/<fuso>`, já que o `date` não falha; no Windows, pela exceção do `pwsh`. A imagem Docker garante o pacote `tzdata`, e o instalador Windows exige `pwsh` 7.
3. O horário local é calculado por um processo externo a partir da época Unix (`time.diff(instante, "1970-01-01T00:00:00Z")`), e a lógica de agenda recebe só o texto `AAAA-MM-DD HH:MM`.

A limitação vira a solicitação `doc/solicitacoes-mhl/resolvidas/fuso-horario.md`. A homologação do `pwsh` no Windows fica para a Fase 11.

## Achado lateral — mascaramento de segredos no log

**Pergunta.** Surgiu no F00-T10, quando o log `token_errado: …` saiu como `token_[REDACTED]: …`. Quais valores o runtime mascara na saída?

**Programa.** Um workflow descartável de três steps: um `log` com os valores literais, a leitura por `env()` de dez variáveis (`X_TOKEN`, `X_API_KEY`, `X_SECRET`, `X_PASSWORD`, `X_PASS`, `X_AUTH`, `X_SENHA`, `X_CHAVE`, `X_CREDENCIAL`, `X_PAT`, com os valores `v-token`, `v-key`…) e o mesmo `log` literal depois.

**Saída observada.**
```text
antes:  v-token v-key v-secret v-password v-pass v-auth v-senha v-chave v-credencial v-pat
de_env: [REDACTED] v-key [REDACTED] [REDACTED] v-pass v-auth v-senha v-chave v-credencial v-pat
depois: [REDACTED] v-key [REDACTED] [REDACTED] v-pass v-auth v-senha v-chave v-credencial v-pat
```

**Correção (2026-12-06).** A conclusão original dizia que `API_KEY` não era mascarado. Era um artefato da sonda: o valor de teste `v-key` tem 5 caracteres, e o runtime ignora valores curtos. A regra está em `internal/features/auth/resolver.go` (`LooksSecretName` e `plausibleSecret`) e foi reconferida com valores longos:
```text
$ env -i … X_TOKEN=valor-token-1 X_API_KEY=valor-api-key-2 ANTHROPIC_API_KEY=valor-anthropic-3 CODEX_API_KEY=valor-codex-4 \
      X_PASS=valor-pass-5 X_AUTH=valor-auth-6 X_PAT=valor-pat-7 X_SENHA=valor-senha-8 X_CREDENCIAL=valor-credencial-9 \
      X_CREDENTIAL=valor-credential-10 CURTO_TOKEN=curto X_CHAVE=valor-chave-11 mhl run mascara.mh --env-file /dev/null
depois: [REDACTED] [REDACTED] [REDACTED] [REDACTED] valor-pass-5 valor-auth-6 valor-pat-7 valor-senha-8 valor-credencial-9 [REDACTED] curto valor-chave-11
```

**Conclusões.**
- Um valor lido por `env("NOME")` passa a ser mascarado em toda saída seguinte, inclusive quando aparece como texto literal, se o nome contiver `TOKEN`, `SECRET`, `PASSWORD`, `PASSWD`, `PASSPHRASE` ou `CREDENTIAL`, ou `KEY` junto de `API`, `ACCESS`, `PRIVATE`, `SECRET`, `CLIENT`, `ENCRYPT` ou `SIGNING`. Assim, `ANTHROPIC_API_KEY`, `OPENAI_API_KEY` e `CODEX_API_KEY` são mascaradas.
- Só entram valores com 6 ou mais caracteres que não sejam número nem `true`, `false`, `yes`, `no`, `null` ou `none`.
- `env("NOME", "padrao")` não mascara, como a skill `mhl-tools` documenta.
- `PASS`, `AUTH`, `PAT` e nomes em português (`SENHA`, `CHAVE`, `CREDENCIAL`) **não** são mascarados, e não há forma explícita de marcar um valor como segredo. A regra de nome não está documentada nas skills.

**Consequência.** Não muda o desenho: credenciais continuam fora de logs (`AGENTS.md`), e o mascaramento é só uma rede de segurança. As credenciais com nome definido pelo Dracarys terminam em `_TOKEN` e são lidas com `env(nome)`, sem padrão. As de nome fixado pelo fornecedor também são mascaradas. A falta de documentação e de marcação explícita virou a [solicitação de mascaramento de segredos](solicitacoes-mhl/resolvidas/mascaramento-de-segredos.md).


## Verificação do MHL 3.1.0 e do `mhl.data.sqlite` 1.0.1

**Pergunta.** O MHL 3.1.0 e a release `packages-v1.1.1`, publicados em 2026-12-06, atendem as seis [solicitações](solicitacoes-mhl/)? O projeto continua passando com eles?

**Versões.**
- `mhl version` → `mhl 3.1.0`. O binário instalado em `~/.mhl/bin/mhl` tem o mesmo sha256 (`f3a81e7a…`) do `mhl-3.1.0-darwin-arm64.tar.gz` publicado, cujo sha256 (`97b4cc6a…`) confere com o `checksums.txt` da release `v3.1.0`.
- `mhl.data.sqlite` 1.0.1 na release `packages-v1.1.1`: `…/packages-v1.1.1/mhl-sql-sqlite.tar.gz#sha256=fd50dfc293de380b151d6f5a837fa0673baa44763d5b34efe3a31d45228dc03b`, conferido pelo `mhl extension bundle`. O `doctor` dá `ok    mhl.data.sqlite 1.0.1 (bundled with mhl)`. A cópia local em `~/dev/mhl-lang/src/mhl-packages/dist/release/` é um build `snapshot` (`a2932f92…`) e não serve de pin.
- As skills da 3.1.0 em `~/dev/mhl-lang/skills` diferem das copiadas em `.claude/skills` só em `mhl-tools/SKILL.md` e `mhl-language/references/stdlib.md`, que documentam os recursos abaixo.

**Programas.** Em [`specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.1.0/`](../specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.1.0/), um diretório por solicitação. Os de SQLite rodam com `MHL_BUNDLED_EXTENSIONS` apontando para um bundle gerado do `pin.json` da pasta. O fuso e o SQLite também rodaram no contêiner `alpine:3.20` arm64, sem `/usr/share/zoneinfo`, com o `mhl` 3.1.0 oficial para linux-arm64 (sha256 conferido com o `checksums.txt`).

**Saída observada.**
```text
# sqlite/: mhl test sqlite.test.mh → 9 passed (macOS e Alpine); mhl test dir → 2 passed, cada arquivo no seu banco
criterion_1: One conta 1 linha e Two conta 2, em one.db e two.db
criterion_2: OneReader.exec: sql-sqlite: exec is disabled (read_only: true) — this extension is for DQL
criterion_3: path calculado por Where.path() grava em a.db e depois em b.db; voltar para a lê 1 linha
criterion_4: busy_timeout one={"timeout":1234} two={"timeout":4321}

# tz/: mhl run tz.mh (macOS; Alpine sem zoneinfo e com TZ=Asia/Tokyo dão o mesmo)
sp=10:00  ny_dec=08:00  ny_jul=09:00  rfc=2026-12-03T10:00:00-03:00  mst=08:00 EST  utc=13:00
parse=2026-12-03T13:00:00Z   (time.parse("2026-12-03 10:00", "yyyy-MM-dd HH:mm", zone: "America/Sao_Paulo"))
unknown: time.format: unknown time zone "America/Nao_Existe"
local: time.format: time zone "Local": name an IANA zone such as "America/Sao_Paulo" or "UTC"

# env/: env -i PATH HOME KEEP_X=kept mhl run child.mh --env-file agent.env (SECRET_X vem do --env-file)
inherit=[from-env-file][kept]   remove=[][kept]   clear=A=1   exec_all=one[] two[][b]
agent=[][kept][from-agent]      (agent cli com env_remove e env)
o mesmo nome em env e em env_remove → cmd.exec: env: "KEEP_X" is both set in env and listed in env_remove

# timeout/: mhl run batch.mh, timeout: 2s e on_timeout: "result"
[{"exit_code":0,"stdout":"fast\n","timed_out":false},{"exit_code":-1,"stdout":"before\n","timed_out":true},{"exit_code":4,"timed_out":false}]
nenhum "sleep 30" sobra depois, nem o iniciado em segundo plano pelo item lento
sem a opção → cmd.exec [...]: tools: command "sh" cancelled: context deadline exceeded
on_timeout: "ignore" → cmd.exec: on_timeout must be "error" or "result", got "ignore"
grace.mh: o filho que trata TERM não recebe SIGTERM: o estouro mata o grupo com SIGKILL na hora

# mask/: X_SENHA, X_PAT e SHORT_TOKEN lidos com sensitive: true
after: [REDACTED] [REDACTED] [REDACTED] [REDACTED] [REDACTED]
held: [REDACTED]; OTHER_SENHA sem sensitive continua em claro
checkpoint: nenhum valor em claro; a var guarda {"__mhl_secret_ref__": "env(\"X_SENHA\")"}
typo.mh: mhl lint → No problems found.; mhl run → env(): unknown argument "sensitve"

# a2a/: mhl serve a2a --principal-header X-Sender, com MHL_SERVE_TOKEN
X-Sender: drogon → 200 {"principal": "drogon"};  X-Sender: gendry → 200 {"principal": "gendry"}
sem o cabeçalho → "";  sem --principal-header → "";  sem token ou token errado → 401 unauthorized
--principal-header sem token → recusa partir: "without the shared gateway↔mhl secret the header is client-spoofable"
```

**Projeto.** Em `src/agents`, com o 3.1.0: `mhl lint .` → `No problems found.`; `mhl test .` → `653 passed, 0 failed`, tanto com o bundle do sqlite 1.0.0 quanto com o do 1.0.1. Nenhum código usa argumento nomeado em `env()`, que a 3.1.0 passou a recusar.

**Conclusões.**
- As seis solicitações foram atendidas, conforme os critérios de aceite de cada uma. Ficam sem verificação os critérios de Windows: ambiente do filho, timeout no lote e fuso.
- O estouro de `timeout:` no `cmd.exec` e no `cmd.exec_all` mata o grupo com SIGKILL, sem a carência que o `timeout -k` dá. No Windows a árvore também é encerrada direto. A carência do runtime (`DefaultKillGrace`, 10 s) só vale para agentes.
- O `--principal-header` confia no cabeçalho de quem tem o token. Com um token só, qualquer remetente pode se declarar outro. A identidade forte continua sendo um token por remetente, ou um gateway que fixe o cabeçalho.
- O lint não acusa argumento nomeado desconhecido em `env()`; a execução acusa.
- `env(nome, sensitive: true)` mascara o valor qualquer que seja o tamanho, inclusive em branco. Com `X_TOKEN=" "`, todo espaço da saída seguinte vira `[REDACTED]` (`Validate[REDACTED]a[REDACTED]step:`); com `X_TOKEN="a"`, toda letra `a` (`v[REDACTED]lue`). Programa: `mask/blank.mh`. O código contorna com `Config.env_value`, que só relê com `sensitive: true` um valor que não está em branco; um valor de 1 a 5 caracteres ainda desfigura a saída. [Solicitação](solicitacoes-mhl/resolvidas/sensivel-em-valor-curto.md), resolvida no [MHL 3.2.0](#verificação-do-mhl-320-e-do-mhla2a-110).
- Uma `tool` com um método chamado `run` passa no lint, mas qualquer chamada a ela falha na execução com `undefined variable "<Tool>"`. Programa: `run-method/run-method.mh`. O projeto não tem método com esse nome; basta evitá-lo.
- A base de fusos embutida só entra quando o sistema não tem a sua: o runtime chama o `time.LoadLocation` do Go, que procura antes em `/usr/share/zoneinfo`. Os resultados de conversão são os mesmos, mas no macOS, cujo disco não diferencia maiúsculas, `america/sao_paulo` é aceito; no `alpine:3.20` (sem `zoneinfo`) e no `debian:bookworm-slim` (com `tzdata`), é recusado. `Brazil/East`, `EST5EDT`, `UTC` e `Etc/UTC` são aceitos nos três; `Brazil/Sao_Paulo`, `GMT-3` e `America/Nowhere` são recusados nos três. Programa: `tz/names.mh`.

**Consequência.** A adoção do 3.1.0 e os contornos que ela permite remover estão em "Bloqueios e decisões" do [`progresso.md`](../specs/progresso.md#bloqueios-e-decisões).

## Verificação do MHL 3.2.0 e do `mhl.a2a` 1.1.0

**Pergunta.** O MHL 3.2.0 e o `mhl.a2a` 1.1.0, publicados em 2026-12-07, atendem as solicitações [7](solicitacoes-mhl/resolvidas/sensivel-em-valor-curto.md) e [8](solicitacoes-mhl/resolvidas/cliente-a2a.md)? O projeto continua passando com o 3.2.0?

**Versões.**
- `mhl version` → `mhl 3.2.0`, do `mhl-3.2.0-darwin-arm64.tar.gz` da release `v3.2.0`, com sha256 `46a05332dc5f5f2aa82ea63ca5f63dfcb739b38c35da5d8be77804bd6a5a4023`, que confere com o `checksums.txt`. O binário ficou numa pasta de rascunho; o `~/.mhl/bin/mhl` do projeto continua no 3.1.0.
- `mhl.a2a` 1.1.0, da release `packages-v1.2.0`: `…/packages-v1.2.0/mhl-a2a.tar.gz#sha256=052e0b8a73b6ef6b6ecea0ed9717cddedd5692c305d3dbccdf0a052ce761bcfe`.
  - O 3.2.0 ainda lista a `packages-v1.1.1`: `mhl extension install mhl.a2a` instala o 1.0.0.
  - O 1.1.0 só entra pela URL e com `--allow-unofficial`, porque desde o 3.2.0 os ids `mhl.*` são reservados aos pacotes listados. O lock o marca com `"unofficial": true`.
  - O código da linguagem já lista a `packages-v1.2.0`, mas isso só chega numa release seguinte do runtime.
- As skills do 3.2.0 em `~/dev/mhl-lang/skills` diferem das copiadas em `.claude/skills` em três arquivos:
  - `mhl-tools/SKILL.md` documenta o `send` tipado, o `on_error: "result"` e a regra do valor curto;
  - `mhl-agents/SKILL.md` diz que `env()` em `command` e `args` recusa também o valor em branco;
  - `mhl-language/references/stdlib.md` acrescenta `uuid.is_valid` e as opções do `mhl.a2a`.

**Programas.** Em [`specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.2.0/`](../specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.2.0/), com o README que diz como rodar:
- `mask/blank.mh` e `mask/long.mh`, para a solicitação 7;
- `a2a/client/criteria.mh` contra `a2a/server/` (skills `Register`, tipada, e `Wait`, de 3 s), para os critérios 1 a 3 da solicitação 8;
- `a2a/client/plain.mh` contra `a2a/server-wait/` (só `Wait`), para o critério 4.

**Saída observada.**
```text
# mask/: X_TOKEN lido com sensitive: true
X_TOKEN=' '        → value size: 1;  Validate a step: after   (nada mascarado)
X_TOKEN=''         → value size: 0;  Validate a step: after
X_TOKEN='a'        → v[REDACTED]lue size: 1;  V[REDACTED]lid[REDACTED]te [REDACTED] step: [REDACTED]fter
                     (o mesmo que no 3.1.0; a regra agora está documentada na skill mhl-tools)
X_TOKEN='abcdef123' (long.mh) → token is [REDACTED]

# a2a/client/criteria.mh, contra mhl serve a2a (3.2.0) com Register e Wait
1 typed: state=completed data={"issue":42,"status":"registered"}
2 no-wait: returned after 0s state=submitted task_id_set=true
2 get_task after 4s: state=completed data={"label":"y","status":"done"}
3 unknown task: kind=error reason=rpc code=-32001
3 wrong token: kind=error reason=http code=401 http=401
3 server down: kind=error reason=transport code=0
4 plain send error (two skills, as before): … message.metadata.skill is required … (code -32602)

# a2a/client/plain.mh, contra o servidor com só Wait
4 plain send after 3s: state=completed data={"label":"x","status":"done"}
4 token echo: [REDACTED]
```

**Projeto.** Com o 3.2.0 à frente no `PATH` e o bundle do `mhl.data.sqlite` 1.0.1: `mhl lint src/agents` e `mhl lint src/tests` → `No problems found.`; `mhl test src/agents` → `1872 passed, 0 failed`. O código não põe `env()` em `command` nem em `args` de agente, então a recusa do valor em branco não o afeta.

**Conclusões.**
- A solicitação 7 foi atendida. Um valor em branco não é mais mascarado. Um valor curto continua trocado onde aparecer, mas a skill `mhl-tools` documenta a regra, que é a segunda forma aceita pelo critério 2. O contorno `Config.env_value` saiu com a adoção do 3.2.0.
- A solicitação 8 foi atendida pelo `mhl.a2a` 1.1.0 com o servidor do 3.2.0, que devolve a saída também como dado (`data`).
- Três pontos pesam antes de trocar o `common/a2a.mh` pelo pacote:
  - **Instalação.** Até uma release do runtime listar a `packages-v1.2.0`, o 1.1.0 exige `--allow-unofficial`, inclusive no `mhl extension bundle` da imagem.
  - **Timeout.** Cada requisição tem um prazo fixo de 60 s (`defaultTimeout`, em `client.go`), sem propriedade na declaração. O `DROGON_HTTP_TIMEOUT` deixaria de valer para o A2A.
  - **Token.** O pacote lê o token no `headers:` da declaração `extension a2a`, fora de uma `tool`, e a regra de credenciais do `AGENTS.md` pede a leitura dentro de uma `tool`. A [sonda](../specs/fase-00-testes-iniciais-mhl/sondas/mhl-a2a-1.1.0/#token-no-headers-da-declaração) mostrou que os riscos que a regra evita não acontecem:
    - o checkpoint guarda o resultado do `send` e o Agent Card, sem o token;
    - o log e os erros mostram `[REDACTED]`;
    - o processo da extensão recebe só as variáveis do manifesto (proxy e certificados), e o token chega a ele pelo protocolo, sem passar por argv.

    O conflito é com a letra da regra, que precisa citar o `headers:` de extensão quando o pacote for adotado. Há um efeito colateral: sem valor padrão, um `env()` em propriedade de extensão é tratado como credencial, então a URL do Raven, lida com `url: env(...)`, vira `[REDACTED]` em toda saída seguinte, inclusive nos erros de entrega. O contorno é `env(..., default: "")`, que perde a recusa automática da variável ausente; o pedido entrou na [solicitação 9](solicitacoes-mhl/resolvidas/timeout-do-cliente-a2a.md).

**Consequência.** O projeto adotou o MHL 3.2.0 em 2026-12-07 (decisão do usuário): runtime do host, imagem, skills e `Config.env_value`, que deixou de reler a variável. O `common/a2a.mh` continua, e o prazo fixo virou a [solicitação 9](solicitacoes-mhl/resolvidas/timeout-do-cliente-a2a.md).

## Verificação do MHL 3.3.1 (solicitação 10)

**Pergunta.** O MHL 3.3.1, publicado em 2026-12-07, atende a [solicitação 10](solicitacoes-mhl/resolvidas/saida-das-skills-servidas.md)? Ou seja: o `mhl serve a2a` passa a escrever no stdout a saída das skills servidas, mascarada e identificável por tarefa? O projeto continua passando no lint?

**Versões.**
- `mhl version` → `mhl 3.3.1`, da release `v3.3.1` do `mhl-core-runtime`. Os sha256 conferem com o `checksums.txt`:
  - `mhl-3.3.1-darwin-arm64.tar.gz`: `e2ddb9a9139b425a7a079d95e753c21516b2d5c4a09b830c0c82b5b317ef554e`;
  - `mhl-3.3.1-linux-amd64.tar.gz`: `7d079c4a6e6600dfc0371b84cdb0217fa7dfd251fc2791847e0d130eaf130c10`.
- Os binários ficaram numa pasta de rascunho. O `~/.mhl/bin/mhl` do projeto continua no 3.2.0.

**Programas.** A skill `Echo` de [`sondas/observabilidade/a2a-stdout/skills-3.3.1/`](../specs/fase-00-testes-iniciais-mhl/sondas/observabilidade/a2a-stdout/skills-3.3.1/Echo.mh) parte da sonda da F12-T01 e escreve com `log()`, `log.info()`, `log.warn()` e `fs.append("/dev/stdout", …)`. Ela também escreve um valor lido com `env("PROBE_TOKEN", sensitive: true)`. Os comandos estão no [README da sonda](../specs/fase-00-testes-iniciais-mhl/sondas/observabilidade/README.md#com-o-mhl-331-2026-12-07):
- no macOS, uma chamada e depois duas simultâneas;
- no Linux, o binário linux-amd64 montado na imagem `dracarys/dracarys:test`.

**Saída observada** (trecho; todas as tarefas terminam `completed`):
```text
# macOS: stdout do servidor; stderr vazio; o segredo aparece 0 vez nos dois
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] session: 7b8ff86a5ffb94c1cc693f57edfecc4b
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] step: Answer
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] via-log one
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] [INFO] via-log-info one
via-dev-stdout one
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] secret [REDACTED] one
[Echo task=83c64ce2f77bdaf52ad99a9ed7b13fca] [WARN] via-log-warn one
[Echo task=9d5c7d097a66285b4b684da1c2b79fc5] via-log alpha
[Echo task=dd07b302ca057fe592e5620337ffdc22] via-log beta

# Linux: docker logs
[Echo task=472a3b9ad378d76b5a888f14de71a7e2] via-log linux
[Echo task=472a3b9ad378d76b5a888f14de71a7e2] secret [REDACTED] linux
```

**Critérios da solicitação.**
1. O `log()` e o `log.*` de uma skill servida saem no stdout do servidor, no macOS e no Linux. **Atendido.**
2. As linhas de tarefas simultâneas se distinguem pelo prefixo `[<skill> task=<id>]`, com o id da tarefa A2A. **Atendido.**
3. Um valor lido com `sensitive: true` sai `[REDACTED]`, e o segredo aparece 0 vez no stdout e no stderr. **Atendido.**
4. As linhas `session:` e `step:` da execução também saem, com o mesmo prefixo. A linha escrita em `/dev/stdout` continua saindo, sem prefixo. **Atendido.**

**Projeto.** Com o 3.3.1 e o bundle do `mhl.data.sqlite` 1.0.1, `mhl lint src/agents` e `mhl lint src/tests` → `No problems found.` A suíte `mhl test` com o 3.3.1 fica para a adoção.

**Mudanças do 3.3.0 que chegam junto** (CHANGELOG do runtime):
- **`env("KEY", sensitive: false)`.** Numa propriedade de extensão ou em `command`, `args`, `env`, `cwd` e `log` de agente, mantém o valor obrigatório e legível. Isso resolve o efeito colateral da URL do Raven descrito na verificação do 3.2.0.
- **`mhl.a2a` 1.2.0.** O `mhl extension install` passa a instalar os pacotes da `packages-v1.3.0`, entre eles o `mhl.a2a` 1.2.0. A declaração `extension a2a` ganha a propriedade `timeout`. É o pedido da [solicitação 9](solicitacoes-mhl/resolvidas/timeout-do-cliente-a2a.md), que ainda precisa de verificação própria.
- **Propriedade de extensão não declarada vira erro**, no `mhl lint` e antes da extensão subir. O projeto não declara extensão além do `mhl.data.sqlite` e passou no lint.

**Conclusão.** A solicitação 10 foi atendida pelo MHL 3.3.1. Nos servidores `raven-a2a-*`, o `log()` das skills passa a chegar ao stdout do contêiner, como a D1 da observabilidade pedia. Para o projeto valer disso, falta adotar o 3.3.1, o que é decisão do usuário: runtime do host, imagem com sha256 e skills. Até lá, o evento das skills servidas vai só para o arquivo.

## Verificação do MHL 3.5.1 e do `mhl.a2a` 1.2.0 (solicitação 9)

**Pergunta.** O MHL 3.5.1, publicado em 2026-12-08, e o `mhl.a2a` 1.2.0, que ele lista, atendem a [solicitação 9](solicitacoes-mhl/resolvidas/timeout-do-cliente-a2a.md)? O projeto continua passando com o 3.5.1? O que muda em relação ao 3.2.0 adotado?

**Versões.**
- `mhl version` → `mhl 3.5.1`. O binário de `~/.mhl/bin/mhl` (sha256 `7d500a6a…3be9`) é o mesmo do `mhl-3.5.1-darwin-arm64.tar.gz` da release `v3.5.1`, que confere com o `checksums.txt` (`189f87a9…5768`). Os arquivos Linux do `checksums.txt` são:
  - `mhl-3.5.1-linux-amd64.tar.gz`: `b58848a774ebc5964326ab866398e8bac708b34f297e05d44bad3ee71e6dbf5a`;
  - `mhl-3.5.1-linux-arm64.tar.gz`: `df53c00cd1591ebd554b301668dbd909676c36154a7f9f847eddfe8f26221111`.
- O 3.5.1 lista a `packages-v1.4.0`. Essa release traz o `mhl.a2a` 1.2.0, o mesmo da `packages-v1.3.0`, que o 3.3.0 já listava, e o `mhl.data.sqlite` 1.0.1, a mesma versão da `packages-v1.1.1`, mas gerada de novo:
  - `mhl-a2a.tar.gz`: `1c696ff194a143f284048d2e1b5cdd697fe803e2197f6fb5b8f616439354f555`;
  - `mhl-sql-sqlite.tar.gz`: `2bafa4915f9a8e94f99794ee96df59d17446c3936d1c561ce5b5470b87b73ecf`.
- `mhl extension install mhl.a2a` instala o 1.2.0 por id, sem `--allow-unofficial`, e o lock não traz `"unofficial"`.
- As skills da tag `v3.5.1` do `mhl-lang` diferem das do 3.2.0 em seis arquivos. As novidades cobrem `sandbox`, `guard`, model engines, `eval`, tracing, `env(…, sensitive: false)` e a propriedade de extensão desconhecida.

**Programas.** Em [`specs/fase-00-testes-iniciais-mhl/sondas/mhl-a2a-1.2.0/`](../specs/fase-00-testes-iniciais-mhl/sondas/mhl-a2a-1.2.0/), com o README que diz como rodar, um programa por critério da solicitação e `mask.mh`, para o achado lateral.

**Saída observada** (trecho; a saída completa está no README da sonda):
```text
1 env property: after 2s kind=error reason=transport code=0 message=… Post "http://127.0.0.1:18852/": context deadline exceeded
1 literal: after 2s kind=error reason=transport code=0
1 per call: after 3s kind=error reason=transport code=0     (declaração com 30s, chamada com 3s)
2 no property: after 60s kind=error reason=transport code=0
3 long skill: after 70s kind=task state=completed data={"status":"done"}
typo.mh:4: error: a2a "Typo": unknown property "poll_timout" — the a2a extension declares only url, headers, timeout, poll_interval, poll_timeout
5 error: … Post "http://127.0.0.1:18853/": dial tcp 127.0.0.1:18853: connect: connection refused
5 later text: calling http://127.0.0.1:18853/ again
5 token echo: [REDACTED]
… Plain.send: auth: environment variable "PROBE_URL" is missing or empty
… Plain.send: auth: environment variable "PROBE_URL" is blank (whitespace only)
mask: after [REDACTED] kind=error reason=transport            (timeout: env("PROBE_TIMEOUT"), sem sensitive: false)
mask: the text [REDACTED] and the word [REDACTED]econds
```

**Critérios da solicitação.**
1. Com `timeout: env("PROBE_TIMEOUT", sensitive: false)` e `PROBE_TIMEOUT=2s`, o envio sem espera a um servidor mudo volta em 2 s com `kind=error`, `reason=transport` e `code=0`. O literal `timeout: 2s` dá o mesmo resultado. **Atendido.**
2. Sem a propriedade, a mesma chamada leva 60 s. **Atendido.**
3. Com `timeout: 2s` e `poll_timeout: 300s`, o `send` com espera a uma skill de 70 s completa com `state=completed`. **Atendido.**
4. `poll_timout: 5s` é erro no `mhl lint` e na execução, antes de qualquer requisição. **Atendido.**
5. Com `url: env("PROBE_URL", sensitive: false)`, a URL aparece no erro e no texto escrito depois, e o token do `headers:` continua `[REDACTED]`. **Atendido com a marcação explícita** do MHL 3.3.0. Pela letra do critério, sem `sensitive: false`, a URL continua `[REDACTED]` (`urlnomark.mh`): o runtime não seguiu as propriedades que o pacote declara sensíveis e preferiu a marcação explícita, que cobre o mesmo uso.
6. Com a URL ausente ou em branco, a chamada é recusada antes de qualquer requisição. **Atendido.**

O comportamento esperado 2, o prazo por chamada, também foi atendido: `timeout: 3s` numa chamada substitui os 30 s da declaração.

**Achado lateral.** Numa propriedade de extensão, um `env()` sem `sensitive: false` é mascarado, ainda que não seja segredo. Um valor curto, como o `2s` de um prazo, some de toda saída seguinte, inclusive dentro de outras palavras (`[REDACTED]econds`). Na troca do `common/a2a.mh` (F07-T12), a URL e o prazo vão com `sensitive: false`.

**Projeto.** Com o 3.5.1 e o bundle do pin novo:
- `mhl lint src/agents` e `mhl lint src/tests` → `No problems found.`, sem mudança no código;
- `mhl test src/agents` → 4150 passed, 0 failed, 1 incomplete (4m42s), o mesmo total do 3.2.0. O incompleto é o loop habilitado do Samwell, que só roda no Linux;
- `dotnet test src/Dracarys.slnx` → 184 e 134 passed;
- imagem: `mhl version` → `mhl 3.5.1` e `mhl.data.sqlite 1.0.1 bundled [data] ok`, com o bundle gerado do pin novo;
- E2E, cada um em pilha nova e com `down -v` no fim:
  - `issues.test.mh` → 75 passed;
  - `execution.test.mh` → 85 passed;
  - `sync.test.mh` → 49 passed;
  - `fix.test.mh` → 159 passed (6m35s).
- O `raven-a2a-drogon` do E2E mostra no stdout as linhas das skills, como `[RegisterIssue task=…] step: Register`.

**Mudanças de 3.3.0 a 3.5.1 que tocam o projeto** (CHANGELOG do runtime):
- **Pin do SQLite (3.2.0, efeito no 3.5.1).** Desde a 3.2.0, o `mhl extension bundle` só aceita um pacote `mhl.*` que seja o arquivo da lista oficial do runtime. O pin da `packages-v1.1.1` passou no 3.2.0, que listava essa release. O 3.5.1 o recusa: `ids starting with "mhl." are reserved for the official packages, and this is not the archive the official list pins`. O pin foi para a `packages-v1.4.0`. O binário do `mhl.data.sqlite` mudou, mas o `extension.mh` e o `README.md` do pacote são iguais.
- **Log das skills servidas (3.3.1).** Os servidores `raven-a2a-*` passam a ter o `log()` das skills no stdout do contêiner ([solicitação 10](solicitacoes-mhl/resolvidas/saida-das-skills-servidas.md)).
- **Timeout de step e cancelamento dentro de tools (3.4.0).** Os daemons não usam timeout de step, então nada muda neles.
- **Resume de `parallel` (3.5.1).** O projeto não usa `parallel` nem `--resume`.
- **Recursos novos do 3.4.0, não adotados:**
  - model engines (`engine:` com `extension model` e `tools:`);
  - `sandbox:` em agentes `cli/*` e em `cmd.exec`;
  - `eval` e `mhl eval`;
  - `guard`;
  - tracing por `MHL_TELEMETRY` e `mhl.otel`;
  - a receita `deploy/container`.

  Ficam registrados no `plano.md` ("Recursos do 3.4.0 fora do desenho") para decisão do usuário.

**Consequência.** O projeto adotou o MHL 3.5.1 em 2026-12-09 (decisão do usuário):
- runtime do host;
- imagem, com o sha256 da `v3.5.1`;
- pin do `mhl.data.sqlite` na `packages-v1.4.0` e bundles de desenvolvimento gerados de novo;
- skills da tag `v3.5.1`;
- `mhlproj.json`.

A solicitação 9 foi resolvida, e a troca do `common/a2a.mh` pelo `mhl.a2a` 1.2.0 é a tarefa F07-T12.

## Processo em segundo plano (Drogon contínuo)

**Pergunta.** O Drogon contínuo dispara um processo de execução por comando e segue o loop sem esperar por ele (decisão do usuário de 2026-12-06). O MHL 3.1.0 não tem um `cmd` que volte antes de o processo terminar. Um `cmd.exec` de `sh -c 'nohup … &'` serve? Ele volta na hora? O processo segue depois do fim do `mhl run` que o lançou? O `env_remove:` vale para ele? O que acontece quando o `mhl` é o PID 1 de um contêiner?

**Programas.** Em [`specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.1.0/detach/`](../specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.1.0/detach/):
- `launch.mh` lança `worker.mh` com `cmd.exec(["sh", "-c", "nohup \"$0\" run \"$1\" … </dev/null >\"$2/worker.log\" 2>&1 &", mhl, worker, out], timeout: "10s", on_timeout: "result", env_remove: ["PROBE_SECRET"])` e termina;
- `worker.mh` espera, grava o próprio ambiente e o pai, e marca o fim;
- `check.sh` confere o resultado;
- `supervisor.mh` é o lançador de longa duração, como o Drogon: lança o processo, fica vivo enquanto ele termina e lista os processos zumbis;
- `noredirect.mh` lança `nohup sleep 3 &` sem redirecionar a saída.

No Linux, rodou no `debian:bookworm-slim` arm64, com o `mhl` 3.1.0 oficial para linux-arm64 (sha256 `1e5bf95a…`, conferido com o `checksums.txt` da release `v3.1.0`) como PID 1, sem e com `docker run --init`.

**Saída observada.**
```text
# macOS: PROBE_SECRET=s3cr3t-value mhl run launch.mh …; ./check.sh
exit=0 timed_out=false before=2026-12-06T14:44:52Z after=2026-12-06T14:44:52Z
launcher took 0s
worker done: 2026-12-06T14:44:55Z          ← 3 s depois do fim do lançador
secret in worker env: 0
worker parent: 37715 37714 0 1             ← pid, pgid, sessão, ppid: adotado pelo launchd

# macOS: mhl run noredirect.mh
exit=0 before=2026-12-06T14:50:59Z after=2026-12-06T14:51:02Z   ← o cmd.exec esperou o sleep 3

# Linux, mhl como PID 1, sem init
launch exit=0
pid1: mhl
zombies: [18 (mhl) Z ppid=1]

# Linux, docker run --init
launch exit=0
pid1: docker-init
zombies: []
worker done: true, secret in worker env: false
```

**Conclusões.**
- O `cmd.exec` de `sh -c 'nohup … &'` volta na hora, desde que a saída do processo vá para um arquivo. Se ela ficasse na saída herdada, o `cmd.exec` esperaria o fim do processo para fechar a captura.
- O processo lançado segue depois do fim do `mhl run` que o lançou e recebe o ambiente já filtrado pelo `env_remove:`.
- Ele fica no grupo de processos do `sh`, que termina logo. Por isso, o fim ou o SIGKILL do lançador não o atinge.
- Como PID 1, o `mhl` não recolhe os processos órfãos, e cada processo de execução que termina vira zumbi. Com um init como PID 1 (`docker run --init`, ou `init: true` no Compose), não sobra nenhum.
- O Windows fica para a Fase 11, com `Start-Process`.

**Consequência.** O desenho do Drogon contínuo no [`plano.md`](../specs/plano.md) usa esse disparo, com `init: true` no serviço `drogon`. Não é preciso uma solicitação ao MHL: o disparo funciona com o que a 3.1.0 oferece.

## Observabilidade (F12-T01)

> Em 2026-12-07 a Fase 12 voltou a ser proposta, e o emissor (`common/events.mh`) saiu do código. As conclusões abaixo continuam valendo como achados do MHL 3.2.0, para quando a observabilidade for retomada.

**Pergunta.** A [Fase 12](../specs/fase-12-observabilidade/spec.md) grava um evento por fato num arquivo JSONL por processo e um arquivo de status por processo de longa duração (decisões D1 a D6). Antes do emissor (`common/events.mh`), quatro pontos do MHL 3.2.0:
1. Como reescrever o status sem que um leitor (o `operations/status.mh`, o healthcheck) veja o arquivo vazio ou pela metade, se o MHL não tem `rename`?
2. Dois processos `mhl` podem acrescentar linhas ao mesmo arquivo ao mesmo tempo? Isso decide entre um arquivo por processo e um por papel (os processos de execução do Drogon rodam vários ao mesmo tempo).
3. O `context.session_id` identifica o processo num `loop workflow`? E numa skill servida?
4. Quanto custa um evento por fato ao lado de um SQLite em WAL?

**Programas.** Em [`specs/fase-00-testes-iniciais-mhl/sondas/observabilidade/`](../specs/fase-00-testes-iniciais-mhl/sondas/observabilidade/), com o comando e a saída de cada um no README. Rodaram no macOS arm64 (APFS) e no Linux, na imagem `dracarys/dracarys:test` (`linux/amd64`, emulada pelo Rosetta), com os arquivos num volume nomeado ext4.

**Saída observada (resumo).**
```text
# 1. status, 90000 leituras concorrentes com o escritor
fs.write direto  → macOS {"empty":5243,"torn":0}   Linux {"empty":2596,"torn":1}
.tmp + mv -f     → macOS {"empty":0,"torn":0}      Linux {"empty":0,"torn":0}
custo do mv por reescrita: ≈ 1,6 ms (macOS), ≈ 12 ms (Linux emulado)

# 2. fs.append concorrente, 2 ou 4 processos, linhas de 300 B a 1 MiB
torn 0, out_of_order 0 em todas as rodadas, macOS e Linux; writer_switches perto do número de linhas

# 3. sessão
loop workflow: o mesmo context.session_id no hook, em cada volta e dentro de uma tool
mhl serve a2a: uma sessão por chamada, o mesmo os.pid() do servidor; o log() da skill não sai no stdout do servidor

# 4. custo de 2000 fatos no SQLite em WAL
macOS db 0,12–0,14 s; db + evento 0,22–0,23 s (≈ 0,05 ms e ≈ 416 B por evento)
Linux emulado db 0,90–1,13 s; db + evento 1,33–1,46 s (≈ 0,2 ms por evento)
```

**Conclusões.**
- **Status atômico.** O `fs.write` trunca e depois escreve, e o leitor concorrente vê o arquivo vazio e, às vezes, só o começo. A escrita num `.tmp` ao lado, seguida de `mv -f` pelo `Shell`, é atômica (`rename(2)` no mesmo sistema de arquivos) e não deixou nenhuma leitura ruim. O custo de um processo filho por reescrita cabe numa reescrita por volta do loop. No Windows, a variante com `Move-Item -Force` foi escrita e fica sem verificação até a Fase 11; uma troca que falha conta como um batimento perdido.
- **Um arquivo por papel.** O `fs.append` grava cada texto numa única chamada `write` com `O_APPEND` (fonte `internal/features/nativeops/fs.go`), e nenhuma linha saiu rasgada com até quatro escritores e linhas de 1 MiB. Por isso o arquivo de eventos é um por agente, papel e dia, `events/<agent>/<process>-<YYYY-MM-DD>.jsonl`, compartilhado pelos processos do mesmo papel, como os processos de execução do Drogon. O campo `session` separa os processos dentro do arquivo. Um arquivo por processo multiplicaria os arquivos (um por comando) sem ganho de integridade. A conferência no NTFS fica para a Fase 11.
- **Sessão.** O `context.session_id` serve de `session` dos eventos e do status: no loop, ele identifica o processo do início ao fim; numa skill servida, identifica a chamada. Uma tool o lê, mas fora de uma execução (`mhl test`) `context` não existe, e o emissor lê o valor dentro de `try`.
- **`os.pid()` existe** no 3.2.0, ao contrário do que a "Situação atual" do spec da Fase 12 supunha. O status o registra; os eventos usam a sessão.
- **Eco no stdout das skills servidas.** O `mhl serve a2a` descarta a saída de cada tarefa (o `Out` do `execsvc` é nulo em `runTask`), então o `log()` de uma skill não chega ao stdout do serviço. Nos servidores `raven-a2a-*`, o evento vai só para o arquivo; nos processos de `mhl run` (loops e processos de execução), vai para o arquivo e para o stdout. Isso contraria em parte a D1 ("repete o evento no stdout") e o F12-CA08 ("o stdout de qualquer serviço") para esses três serviços; o caso ficou na [solicitação 10](solicitacoes-mhl/resolvidas/saida-das-skills-servidas.md). **Correção (2026-12-07):** o MHL 3.3.1 passou a escrever no stdout do servidor o `log()` das skills servidas, mascarado e com o id da tarefa; veja a [verificação do MHL 3.3.1](#verificação-do-mhl-331-solicitação-10). A limitação vale enquanto o projeto estiver no 3.2.0.
- **Segredos em arquivo.** O mascaramento do runtime vale para a saída e para o checkpoint, não para o `fs.append` nem para o `fs.write`: um valor lido com `sensitive: true` sai `[REDACTED]` no stdout e em claro no arquivo. Os eventos e o status levam só identificadores, e o emissor ainda troca por `[REDACTED]`, na mensagem, o valor de cada credencial de `CommonVariables.credential_names()` presente no ambiente do processo.
- **Custo.** Um evento custa a ordem de uma inserção em WAL e fica muito abaixo de qualquer fato de domínio; o volume típico é de ~400 B por evento.

**Consequência.** O rascunho do contrato, [`observabilidade.md`](../specs/fase-12-observabilidade/rascunho/observabilidade.md), adota um arquivo de eventos por agente, papel e dia, o status reescrito por `.tmp` + `mv`, a sessão do `context.session_id` e a regra de mascaramento no emissor. O eco no stdout das skills servidas fica registrado como limitação, na solicitação 10.
