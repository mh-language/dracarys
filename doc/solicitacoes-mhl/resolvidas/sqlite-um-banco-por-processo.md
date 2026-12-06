# Solicitação: uma conexão por declaração no `mhl.data.sqlite`

**Situação.** Resolvida no `mhl.data.sqlite` 1.0.1, da release `packages-v1.1.1` (2026-12-06): uma conexão por declaração. Os critérios 1 a 4 foram verificados no macOS e no Linux. [Verificação](../../investigacao-mhl-3.md#verificação-do-mhl-310-e-do-mhldatasqlite-101).

**Versão testada.** MHL 3.0.0 com o pacote `mhl.data.sqlite` 1.0.0 (release `packages-v1.1.0`, sha256 `6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf`), carregado por bundle, em macOS 26.6.2 arm64. Encontrado na Fase 01, ao escrever `src/agents/common/db.mh` (F01-T05).

**Impacto no projeto.** Cada agente do Dracarys tem o próprio SQLite, apontado por `<AGENT>_DB`. O plano previa uma `extension data` por agente. O sidecar do pacote, porém, abre uma única conexão por processo `mhl`, com o `path` e o `read_only` da primeira chamada, e a reaproveita para todas as declarações seguintes, mesmo com outro `path`. As consequências:
- duas declarações com caminhos diferentes gravam no mesmo arquivo, sem erro;
- `mhl test <dir>` roda todos os arquivos em um processo, então os testes de agentes diferentes compartilham um único banco;
- um processo que precise ler dois bancos, como uma verificação da instalação que confira os quatro agentes, tem de abrir um subprocesso por banco.

O contorno em `db.mh` é uma declaração única cujo `path` vem de uma tool (`Db.path()`), com a escolha do banco feita uma vez por processo (`Db.open(Agent.X)`) e a troca recusada com erro. Nos testes, um arquivo único em `.mhl/test-tmp/db/`. No código do runtime, `internal/extension/external/external.go` dá a todas as instâncias de um pacote o mesmo processo filho, e `mhl.data.sqlite/src/main.rs` (`Server::config`) lê as propriedades só na primeira chamada.

**Passos para reproduzir.**
```mh
extension data Um {
    path: ".mhl/test-tmp/um.db"
    read_only: false
}

extension data Dois {
    path: ".mhl/test-tmp/dois.db"
    read_only: false
}

test duas_declaracoes {
    describe cada_uma_no_seu_arquivo {
        Um.execScript("CREATE TABLE IF NOT EXISTS t (x INTEGER); INSERT INTO t VALUES (1);")
        Dois.execScript("CREATE TABLE IF NOT EXISTS t (x INTEGER); INSERT INTO t VALUES (1); INSERT INTO t VALUES (2);")

        are_equal(Um.queryValue("SELECT count(*) FROM t"), 1)
        are_equal(Dois.queryValue("SELECT count(*) FROM t"), 2)
    }
}
```
Rodar com `MHL_BUNDLED_EXTENSIONS=<bundle> mhl test duas.mh`. O mesmo acontece com duas declarações em arquivos diferentes sob `mhl test <dir>`.

**Comportamento observado.** As duas asserções falham com `expected 3 to equal 1` e `expected 3 to equal 2`: as três linhas foram para `um.db`, e `dois.db` nunca é criado. Um `path` calculado por expressão que muda entre chamadas também fica preso ao primeiro valor.

**Comportamento esperado.** Cada declaração, identificada pelo nome e pelas propriedades resolvidas (como já faz o `declKey` do registro de extensões), usa a própria conexão, aberta no `path` e com o `read_only` dela.

**Critérios de aceite.**
1. No exemplo, `Um` conta 1 linha e `Dois` conta 2, cada uma no seu arquivo.
2. Duas declarações com o mesmo `path` e `read_only: true` e `false` respeitam o modo de cada uma: a de leitura continua recusando escrita.
3. Um `path` que muda entre chamadas abre a conexão do novo caminho, ou falha com uma mensagem clara, mas nunca grava no caminho anterior.
4. O `busy_timeout_ms` e as demais propriedades valem por declaração.
