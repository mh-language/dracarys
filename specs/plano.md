# Plano: o Three-Eyed Raven sincroniza e classifica o monorepo

O que o Raven faz e as regras de classificação estão em [`doc/solucao.md`](../doc/solucao.md). Este plano reúne o desenho técnico, as decisões tomadas e as fases.

## Contexto

Em 2026-12-09, o usuário reduziu o escopo: o projeto tinha ficado complexo demais para a largada. O estado completo, com o histórico das fases 00 a 12, foi copiado para `~/dev/dracarys-backup`. Ficaram aqui a sincronização do Raven (fases 01, 03 e 04 do desenho anterior), as ferramentas comuns que ela usa e o FakeGitHub. O primeiro entregável é a classificação, na Fase 13, e o resto cresce conforme a demanda.

## Decisões do usuário
1. **Escopo** (2026-12-09). Só o Three-Eyed Raven: sincronizar o monorepo, com a estrutura `automation/<id>/**`, e classificar as automações pendentes.
2. **Repositório** (2026-12-09). O trabalho continua em `~/dev/dracarys`. `~/dev/dracarys-backup` guarda o escopo anterior e serve de referência para reaproveitar código quando uma tarefa pedir.
3. **Entrega por pull request** (2026-12-09). O Raven abre o pull request. Há uma branch fixa, `dracarys/classification`, com um único pull request aberto por vez.
4. **Classificação determinística** (2026-12-09). As regras leem o `.csproj`, sem IA.
5. **Contrato mínimo** (2026-12-09).
   - Manifesto: `id`, `kind`, `profile` e `project`.
   - Perfil: `os`, `architecture`, `runtime`, `build_tool` e `requires_desktop`.
6. **Runtime.** MHL 3.5.1, com o `mhl.data.sqlite` 1.0.1 da `packages-v1.4.0` fixado em `src/deployment/extensions.pin.json`.
7. **Idioma** (2026-12-06). O código e os contratos ficam em inglês, e a prosa de `doc/` e `specs/`, em português.
8. **Daemon sem `--resume`** (2026-12-06). O Raven é um `loop workflow` que guarda o estado durável no SQLite.
9. **`~/dev/dracarys-old` fica fora.** Nada dele é usado.

## Fatos do MHL 3.5.1 que moldam o desenho

Fontes: as skills em `.claude/skills/` e o `CHANGELOG.md` de `~/dev/mhl-lang`. A investigação completa das versões 3.0 a 3.5 está no backup, em `doc/investigacao-mhl-3.md`.

- **SQLite.** O pacote `mhl.data.sqlite` 1.0.1 não é vendorizado no projeto, porque o lock do projeto sombrearia o bundle. O desenvolvimento usa um bundle local por `MHL_BUNDLED_EXTENSIONS` (ver `src/agents/README.md`).
  - Cada declaração `extension data` tem a própria conexão, e um `path` calculado é reavaliado a cada chamada. Há uma única declaração, `Sqlite`, em `common/db.mh`.
  - Os argumentos são variádicos, e um array vira um único argumento, em texto JSON.
  - `execScript` roda várias instruções em uma transação, sem parâmetros.
- **Sem leitor de XML.** O `.csproj` é lido como texto, com `extract_content(from, to)` e `split`. `matches` usa RE2 e exige o casamento do texto inteiro.
- **JSON.** `json.stringify` devolve JSON compacto, com as chaves ordenadas. Os arquivos do contrato, com recuo e na ordem dos campos, precisam de um formatador próprio.
- **`cmd.exec`.**
  - Não aceita stdin.
  - O filho herda todo o ambiente do `mhl`, e `env_remove:` tira as credenciais.
  - O estouro do `timeout:` mata o processo com SIGKILL. Com `on_timeout: "result"`, ele volta como resultado.
- **Durações.** Não são valores. O `timeout:` de `cmd.*`, `http.*` e `time.sleep` aceita a string lida de `env()`.
- **Controle de fluxo.** `break` encerra a execução inteira, e num loop `complete()` encerra só a iteração. As `var` são reiniciadas a cada iteração, e `while` para em 10000 voltas.
- **Testes.** `Name.run` não aceita `loop workflow`, e os hooks não rodam sob `mhl test`. Por isso o loop é coberto por testes de processo.
- **Argumentos de tool.** Vinculam por posição, e o lint não acusa a troca de dois valores do mesmo tipo.
- **`env()`.** Devolve `""` quando a variável falta. Com `sensitive: true`, o valor é mascarado em toda saída seguinte, e o checkpoint guarda só a referência.
- **Sinais.** SIGTERM e SIGINT cancelam o step em curso, saem com 1 e não rodam `on session_end`.

## Desenho

### Princípios
- **Lógica em tools.** Os steps só orquestram. As regras são funções puras em `tool`, testadas com `mhl test`. Os efeitos (git, GitHub e SQLite) ficam em métodos separados, idempotentes, porque um step pode rodar duas vezes.
- **Validação na partida.** `RavenConfig` (`raven/lib/raven-config.mh`) declara as variáveis. `raven/validate.mh` as confere na partida, e o loop confere de novo no `on session_start`. A mensagem cita o nome e o problema, nunca o valor.
- **Comandos externos.** Passam pelo `Shell`, que confere o `exit_code`, aplica o timeout e tira as credenciais do ambiente do filho. A exceção é a credencial que a chamada declara em `env_keep`.
- **Git.** Um comando com remoto usa um credential helper que lê a variável do token. O token nunca vai para argv. A guarda `GIT_CEILING_DIRECTORIES` mantém cada comando no próprio repositório.

### Ciclo do Raven

O `loop workflow RavenSync`, em `raven/sync.mh`, faz a cada volta:
1. `Sync.synchronize`, que já existe;
2. quando a sincronização terminou com sucesso, a classificação da versão disponível, dentro de `try`. Uma falha da classificação é registrada e não derruba o loop nem a sincronização;
3. `time.sleep` de `RAVEN_INTERVAL`.

`DRACARYS_MAX_CYCLES` encerra o loop com `break`, só nos testes.

### Classificação

A classificação tem três partes, com as regras puras separadas dos efeitos:

1. **Leitura e regras.** Para a versão disponível:
   - listar `automation/*` com `git ls-tree`;
   - separar as pendentes;
   - ler os `.csproj` de cada uma com `git show`;
   - aplicar as regras de `doc/solucao.md`.

   Nada é lido da árvore de trabalho.
2. **Arquivos.** Gerar os manifestos e os perfis novos e juntar as entradas ao índice existente, com o formatador do contrato.
   - A **impressão digital** do conteúdo gerado é o id de blob do git (`git hash-object`) de uma listagem canônica: caminho e conteúdo de cada arquivo, em ordem de caminho.
   - A impressão digital identifica o conteúdo entre os ciclos, sem estado local.
3. **Publicação.**
   - **Commit.** É montado sobre o commit disponível, num índice temporário (`GIT_INDEX_FILE`), com `hash-object -w`, `update-index --cacheinfo`, `write-tree` e `commit-tree`. A árvore de trabalho da cópia não muda.
   - **Identidade e mensagem.** O autor é `Three-Eyed Raven <raven@dracarys.localhost>`, e a mensagem é `raven: classify <n> automation(s)`.
   - **Push.** O commit vai para `refs/heads/dracarys/classification` com `--force-with-lease`, usando como base a ponta remota lida antes.
   - **Pull request.** O estado do pull request é lido do GitHub a cada ciclo. A descrição carrega a impressão digital num comentário HTML, `<!-- dracarys-classification: <fingerprint> -->`.

   | Situação no GitHub | Ação | Desfecho |
   |---|---|---|
   | Aberto, mesma impressão digital e branch sobre o commit disponível | nada | `up_to_date` |
   | Aberto, outra impressão digital ou outra base | push e `PATCH` do título e da descrição | `updated` |
   | Nenhum aberto, e um fechado sem merge com a mesma impressão digital | nada | `declined` |
   | Nenhum aberto nos demais casos | push e `POST pulls`; um 422 "already exists" leva a nova leitura | `opened` |
   | Falha do push ou do GitHub | registro do erro | `failed` |

   Sem automação pendente, o desfecho é `nothing_pending`. Com pendentes e nenhuma classificada, é `nothing_classified`. Nos dois casos não há chamada ao GitHub.

### Registro

O `schema.sql` do Raven ganha uma tabela de ciclos de classificação, uma linha por ciclo, com:
- o commit avaliado e o desfecho;
- as automações classificadas e as deixadas de fora, com o motivo;
- a impressão digital, o número do pull request e o erro.

Os nomes das colunas entram no glossário na tarefa que cria a tabela.

### Estrutura em `src/`

```text
src/agents/
  common/            config, variables, shell, git, db, clock, monorepo, automation-contract e github, uma tool por arquivo
  raven/
    sync.mh          o loop
    validate.mh      a validação da partida
    schema.sql
    lib/             uma tool por arquivo: raven-config, sync, sync-operations, sync-runs, sync-loop,
                     os tipos em types.mh e os módulos da classificação
    tests/
  tests/             apoio de testes e fixtures de processo
src/tests/
  FakeGitHub/        dublê do GitHub: git por HTTP, REST de pull requests e falhas injetáveis
  Dracarys.Fakes.Tests/
  test-monorepo/     construtor do monorepo de teste e o contrato em inglês
  e2e/               compose com o fake-github e os cenários MO e CL
src/deployment/extensions.pin.json
```

## Fases

| Fase | Situação | Conteúdo |
|---|---|---|
| 00 a 12 | arquivadas em `~/dev/dracarys-backup` | O desenho anterior. Os IDs não são reaproveitados, e o código que ficou ainda cita os IDs das fases 01, 03 e 04. |
| [13](fase-13-classificacao-raven/spec.md) | não iniciada | Classificação pelo Raven: o primeiro entregável. |

## Verificação de ponta a ponta

```sh
export MHL_BUNDLED_EXTENSIONS="$HOME/.cache/dracarys/extensoes"
mhl lint src/agents && mhl lint src/tests
mhl test src/agents && mhl test src/tests/test-monorepo
dotnet test src/Dracarys.slnx
docker compose -f src/tests/e2e/compose.test.yml up -d --build fake-github
mhl test src/tests/e2e
docker compose -f src/tests/e2e/compose.test.yml down -v
```
