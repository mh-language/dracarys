# Fase 01: Fundação

## Objetivo
Criar o projeto MHL dos agentes e as ferramentas comuns que todas as fases usam: configuração, shell, git, banco e relógio. Também os esquemas SQLite dos quatro agentes e a validação de configuração na partida de cada um. Ao fim da fase, qualquer agente se recusa a iniciar com configuração inválida e informa a variável e o problema.

## Dependências
Fase 00 concluída, com as premissas confirmadas ou os ajustes aprovados.

## Cenários cobertos
- **IN-04** Identificar erros de configuração na inicialização, nas variantes "variável obrigatória ausente" e "timeout `abc`".

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F01-E01 | Projeto MHL e pin da extensão `mhl.data.sqlite` 1.0.0 por sha256, distribuída por bundle (decisão da Fase 00) | `src/agentes/mhlproj.json`, `src/implantacao/extensoes.pin.json` |
| F01-E02 | Configuração. Declaração tipada das variáveis, regra pura `problemas(declaracao, brutos)` e `exigir_valida` para o hook | `src/agentes/comum/configuracao.mh` |
| F01-E03 | Shell. Wrapper de `cmd.exec` que confere `exit_code`, com timeout vindo de env | `src/agentes/comum/shell.mh` |
| F01-E04 | Git. Clone, fetch, pull, `rev-parse` completo, `update-ref`, `archive` com `tar` e push com credential helper | `src/agentes/comum/git.mh` |
| F01-E05 | Banco. Abertura, aplicação do esquema, WAL, listas por `json_each` e utilidades de data | `src/agentes/comum/banco.mh` |
| F01-E06 | Relógio. Agora em UTC, deslocamento de teste e conversão para a hora local de um fuso IANA | `src/agentes/comum/relogio.mh` |
| F01-E07 | Esquemas SQLite dos quatro agentes | `src/agentes/{drogon,raven,gendry,samwell}/esquema.sql` |
| F01-E08 | Validação de partida de cada agente | `src/agentes/{drogon,raven,gendry,samwell}/validar.mh` |
| F01-E09 | Referência das variáveis por agente: nome, obrigatoriedade, formato, unidade e padrão | `src/agentes/VARIAVEIS.md` |
| F01-E10 | Seção "Decisões de implementação" na `solucao.md` | `doc/solucao.md` |

## Tarefas
- [ ] **F01-T01** Criar `src/agentes/` com `mhlproj.json` e `src/implantacao/extensoes.pin.json`, no formato `{"extensions": {"mhl.data.sqlite": "https://github.com/mh-language/mhl-core-runtime/releases/download/packages-v1.1.0/mhl-sql-sqlite.tar.gz#sha256=6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf"}}`. A extensão **não** é vendorizada no projeto: o lock do projeto sombrearia o bundle e só traria o binário do host (F00-T08). O desenvolvimento gera um bundle local com `mhl extension bundle src/implantacao/extensoes.pin.json --out <dir> --target <so>/<arq>` e o aponta em `MHL_BUNDLED_EXTENSIONS`. O `.gitignore` exclui `.mhl/` inteiro. Documentar esse passo em `src/agentes/README.md`. (F01-E01)
- [ ] **F01-T02** Escrever `configuracao.mh`:
  - Tipos: `Texto`, `Inteiro` (com mínimo), `Duracao` (`<n>ms|s|m|h`), `Booleano` (`true` ou `false`), `Conjunto` (valores aceitos), `Lista` (separada por vírgula), `Horario` (`HH:MM`), `Fuso` (IANA, validado por `Relogio.fuso_valido`, porque o `date` aceita fuso inexistente sem erro) e `Url`.
  - A regra é pura: `problemas(declaracao, brutos)` devolve uma lista no formato `"<NOME>: <problema>"`.
  - Variável vazia conta como ausente.
  - Nenhuma mensagem cita o valor recebido.
  - `exigir_valida(declaracao)` lê cada variável com `env()` e chama `fail("configuração inválida na partida: …")` uma única vez, com todos os problemas.
  - Nenhum valor é guardado em `var` do workflow. (F01-E02)
- [ ] **F01-T03** Escrever `shell.mh` com `exigir(argv, opcoes)`, que falha com o comando e o stderr resumido, e `tentar(argv, opcoes)`, que devolve `{stdout, stderr, exit_code}`. O timeout vem de env. O estouro do timeout, o binário inexistente e o `cwd` inexistente lançam; `tentar` os converte em resultado com um código próprio. O stdout capturado não tem limite no MHL (F00-T05), então o que vai para o SQLite ou para logs é só um trecho final limitado (por exemplo, 64 KiB). Nenhum argumento sensível é registrado em log. (F01-E03)
- [ ] **F01-T04** Escrever `git.mh`:
  - `clonar(url, branch, dir)`, `buscar(dir)`, `atualizar(dir)` (`pull --ff-only`), `sha(dir, ref)` (40 caracteres), `sha_remoto(dir, branch)` e `atualizar_ref(dir, ref, sha)`.
  - `materializar(dir, sha, destino)`, com `git archive` e `tar -xf`.
  - `publicar(dir, refspec, opcoes)`, com o token por credential helper lido do ambiente e nunca em argv. O helper lê a variável do token e entra por `git -c credential.helper= -c credential.helper=<helper>`, ou pelo equivalente em `GIT_CONFIG_COUNT`/`KEY`/`VALUE`. O argv leva só o nome da variável. O primeiro helper, **vazio**, zera a lista herdada da configuração de sistema e global: sem ele, um `osxkeychain` ou o `manager` do Git for Windows grava o token no cofre do sistema e passa a autenticar com ele mesmo depois de uma troca de token (F00-T11). A regra vale para todo comando `git` com remoto: `clonar`, `buscar`, `atualizar`, `sha_remoto` e `publicar`.
  - A classificação de falha `GIT_TRANSITORIO` ou `GIT_PERMANENTE` vem dos padrões de stderr e do código de saída. (F01-E04)
- [ ] **F01-T05** Escrever `banco.mh` com:
  - `abrir`, uma `extension data` por agente com `path: env("<AGENTE>_BANCO")` e `read_only: false`;
  - `aplicar_esquema(arquivo)` com `execScript`;
  - `ativar_wal()`;
  - `agora()` em UTC no formato ISO 8601 com `Z`;
  - utilidades para lista JSON. (F01-E05)
- [ ] **F01-T06** Escrever `relogio.mh`:
  - `agora_utc()` aplica `DRACARYS_RELOGIO_DESLOCAMENTO`, só quando definido.
  - `hora_local(instante, fuso)` devolve `{data: "AAAA-MM-DD", hora: "HH:MM", segundo}`. Usa `date` com `TZ` no Linux e no macOS e `pwsh` no Windows, conforme `os.platform()`.
  - `fuso_valido(fuso)`: no Linux e no macOS, confere a existência de `/usr/share/zoneinfo/<fuso>`; no Windows, a exceção do `pwsh` (F00-T14).
  - No Windows, o fuso passa por uma regex (`[A-Za-z0-9_+./ -]+`) antes de entrar no `-Command` do `pwsh`, e a mensagem de erro do `pwsh` é registrada sem os códigos de cor ANSI.
  - A época Unix vem de `time.diff(instante, "1970-01-01T00:00:00Z")`; o `date` usa `-d @<época>` no GNU e `-r <época>` no BSD. (F01-E06)
- [ ] **F01-T07** Escrever os esquemas, todos idempotentes (`CREATE TABLE IF NOT EXISTS`), em ISO 8601 UTC e com JSON em colunas `JSON`. (F01-E07)
  - **Drogon:**
    - `perfil` (id, so, versao_so, arquitetura, runtime, ferramenta_compilacao, requer_desktop, definicao JSON, habilitado);
    - `automacao` (id, perfil_id, tipo, caminho, manifesto JSON, habilitada, versao_origem);
    - `catalogo` (uma linha: commit, carregado_em);
    - `comando`:
      - identificação: id UUID, operacao (`execucoes` ou `validacoes`), automacao_id, origem, status;
      - entrada: parametros JSON, chave_idempotencia, hash_conteudo, chave_expira_em;
      - datas: criada_em, iniciada_em, finalizada_em;
      - execução: tentativas, versao_executada, versao_candidata_id, perfil_id, issue_numero;
      - saída: resultado JSON, classificacao_falha, agenda_chave UNIQUE;
    - `tentativa` (comando_id, numero, iniciada_em, terminada_em, desfecho, codigo_falha, mensagem, codigo_saida);
    - `entrega`, a fila de notificações da Fase 07.
  - **Raven:** `sincronizacao` (id, iniciada_em, terminada_em, status, branch, commit, operacao_falha, erro, tentativas), `notificacao` (id_notificacao PK, remetente, operacao, payload JSON, status, resposta JSON, recebida_em, atualizada_em), `vinculo_issue_execucao`, `pull_request` e `release`.
  - **Gendry:** `issue`, `tentativa_correcao`, `candidata`, `validacao`, `encaminhamento` e `entrega`.
  - **Samwell:** `ciclo` (histórico: monorepo, data_local, automacao_id, commit_origem, destino, instancia, status, desfecho, justificativa), `dependencia_avaliada`, `tentativa_ciclo`, `validacao_migracao`, `publicacao` e `entrega`.
- [ ] **F01-T08** Declarar as variáveis de cada agente em `validar.mh`, de acordo com "Configuração por agente" da `solucao.md`. Cada `validar.mh` é um workflow que só valida e encerra; o mesmo `exigir_valida` entra no `on session_start` dos loops das fases seguintes. (F01-E08)
  - **Comuns:** `DRACARYS_INSTANCIA_ID`, `DRACARYS_DADOS` (diretório persistente), `DRACARYS_MONOREPO_URL`, `DRACARYS_MONOREPO` (`dono/repo`) e `GITHUB_API_URL` (padrão `https://api.github.com`).
  - **Drogon:**
    - banco e catálogo: `DROGON_BANCO`, `DROGON_AUTOMACOES_HABILITADAS`, `DROGON_PERFIS_HABILITADOS`;
    - agenda: `DROGON_AGENDADOR_HABILITADO`, `DROGON_AGENDA`, `DROGON_FUSO`;
    - execução: `DROGON_MAX_TENTATIVAS`, `DROGON_LIMITE_SIMULTANEAS`, `DROGON_TIMEOUT_TENTATIVA`, `DROGON_TIMEOUT_CARENCIA`, `DROGON_TIMEOUT_COMPILACAO`, `DROGON_INTERVALO`;
    - triagem: `DROGON_FALHAS_REPETIR`, `DROGON_FALHAS_ABRIR_ISSUE`;
    - credencial e monitor: `DROGON_GITHUB_TOKEN`, `DROGON_RAVEN_URL`, `DROGON_RAVEN_TOKEN`.
  - **Raven:**
    - sincronização: `RAVEN_BANCO`, `RAVEN_BRANCH`, `RAVEN_INTERVALO`, `RAVEN_FUSO`, `RAVEN_MAX_TENTATIVAS`, `RAVEN_TIMEOUT_TENTATIVA`, `RAVEN_FALHAS_REPETIR`;
    - credencial: `RAVEN_GITHUB_TOKEN`.
  - **Gendry:**
    - correção: `GENDRY_BANCO`, `GENDRY_AUTOMACOES_HABILITADAS`, `GENDRY_BRANCH_BASE`, `GENDRY_MAX_TENTATIVAS`, `GENDRY_LIMITE_SIMULTANEAS`, `GENDRY_TIMEOUT_TENTATIVA`;
    - IA: `GENDRY_IA_MODO` (`CLI` ou `API`), `GENDRY_IA_FORNECEDOR` (`claude`, `codex`, `copilot`, `anthropic` ou `openai`), `GENDRY_IA_MODELO`;
    - integrações: `GENDRY_GITHUB_TOKEN`, `GENDRY_API_URL`, `GENDRY_RAVEN_URL`, `GENDRY_RAVEN_TOKEN`.
  - **Samwell:**
    - ciclo diário: `SAMWELL_BANCO`, `SAMWELL_HABILITADO`, `SAMWELL_HORARIO`, `SAMWELL_FUSO`;
    - migração: `SAMWELL_AUTOMACOES_ELEGIVEIS`, `SAMWELL_DOTNET_DESTINO`, `SAMWELL_PERFIS_VALIDACAO`;
    - IA: `SAMWELL_IA_MODO`, `SAMWELL_IA_FORNECEDOR`, `SAMWELL_IA_MODELO`;
    - integrações: `SAMWELL_GITHUB_TOKEN`, `SAMWELL_RAVEN_URL`, `SAMWELL_RAVEN_TOKEN`.
  - Os nomes são definitivos ao fim desta fase e ficam em `VARIAVEIS.md`.
- [ ] **F01-T09** Escrever `VARIAVEIS.md`, com uma tabela por agente: nome, obrigatória, tipo e formato, unidade, padrão e exemplo. Credenciais vêm marcadas como sensíveis. As credenciais com nome definido pelo Dracarys terminam em `_TOKEN`, porque o runtime só mascara no log os valores de variáveis com `TOKEN`, `SECRET` ou `PASSWORD` no nome; as de nome fixado pelo fornecedor (`ANTHROPIC_API_KEY`, `CODEX_API_KEY`) ficam anotadas como não mascaradas (achado lateral da Fase 00). (F01-E09)
- [ ] **F01-T10** Escrever os testes `mhl test` de configuração, shell, git (contra um repositório bare criado em `.mhl/test-tmp/` e limpo ao fim), banco (esquema aplicado duas vezes) e relógio, mais a regra pura de cada `validar.mh`.
- [ ] **F01-T11** Escrever o teste de processo de IN-04, em `src/agentes/testes/partida.test.mh` ou em um script equivalente registrado no relatório. Roda `mhl run <agente>/validar.mh` com o ambiente controlado e confere o código de saída, o stderr e a ausência de valores na mensagem.
- [ ] **F01-T12** Acrescentar à `solucao.md` a seção "Decisões de implementação" com as decisões do plano:
  - reservas por refs;
  - A2A com um servidor por remetente;
  - credencial de IA do Samwell;
  - IA padrão Claude Code;
  - agenda `HH:MM` com fuso;
  - contrato da automação por arquivos;
  - dublês de teste em C#;
  - um serviço por processo no compose;
  - MHL 3.0.0;
  - risco aceito: os processos filhos herdam o ambiente do agente, inclusive credenciais (F00-T05);
  - timeout da tentativa por `timeout -k` (F00-T06);
  - extensão SQLite por `pin.json` e bundle (F00-T08).

  Atualizar "Credenciais mínimas". (F01-E10)

## Resultado esperado
`src/agentes` passa no lint e nos testes. Cada agente tem esquema e validação de partida. Com configuração inválida, `mhl run <agente>/validar.mh` termina com código 1 e uma mensagem em stderr que cita todas as variáveis com problema, sem os valores. Com configuração válida, termina com 0.

## Critérios de aceite
- **F01-CA01**
  - Dado `src/agentes`,
  - quando se roda `mhl lint src/agentes` e `mhl test src/agentes`,
  - então o lint imprime `No problems found.` e os testes saem com código 0.
- **F01-CA02 (IN-04, variável ausente)**
  - Dado o ambiente do Drogon sem `DRACARYS_MONOREPO_URL`,
  - quando se roda `mhl run src/agentes/drogon/validar.mh`,
  - então o código de saída é 1, o stderr contém `configuração inválida na partida` e `DRACARYS_MONOREPO_URL: ausente`, e nenhum valor de variável aparece em stdout, stderr ou `.mhl/state`.
- **F01-CA03 (IN-04, timeout `abc`)**
  - Dado `DROGON_TIMEOUT_TENTATIVA=abc`,
  - quando se valida a partida,
  - então o stderr cita `DROGON_TIMEOUT_TENTATIVA` e o formato esperado, sem o valor `abc`.
- **F01-CA04**
  - Dada uma configuração válida de cada agente,
  - quando se roda cada `validar.mh`,
  - então todos terminam com código 0.
- **F01-CA05**
  - Dado um banco vazio,
  - quando o esquema de cada agente é aplicado duas vezes,
  - então não há erro, e as tabelas e os índices previstos existem (`sqlite_master`).
- **F01-CA06**
  - Dado um comando que sai com código 3,
  - quando executado por `Shell.exigir`,
  - então a chamada falha com o comando e o stderr.
  - Dado um timeout de `1s` vindo de env e um `sleep 5`,
  - então a chamada termina perto de 1 s.
- **F01-CA07**
  - Dado um repositório bare local com um commit,
  - quando `Git.clonar`, `Git.sha` e `Git.materializar` rodam,
  - então o SHA tem 40 caracteres e os arquivos do commit aparecem no destino.
- **F01-CA08**
  - Dados o instante `2026-12-03T13:00:00Z` e o fuso `America/Sao_Paulo`,
  - quando se chama `Relogio.hora_local`,
  - então o resultado é a data `2026-12-03` e a hora `10:00`, no macOS e no contêiner Linux.
- **F01-CA09**
  - Dado `VARIAVEIS.md`,
  - quando comparado com as declarações dos quatro `validar.mh`,
  - então toda variável declarada está documentada, e vice-versa.
- **F01-CA10**
  - Dado um bundle gerado de `src/implantacao/extensoes.pin.json` e apontado em `MHL_BUNDLED_EXTENSIONS`,
  - quando se roda `mhl extension doctor` em `src/agentes`,
  - então `mhl.data.sqlite` 1.0.0 aparece válido, de origem `bundled`, e o pin traz o sha256 `6ed87fc2…`.

## Verificação
```sh
mhl extension bundle src/implantacao/extensoes.pin.json --out "$HOME/.cache/dracarys/extensoes"
export MHL_BUNDLED_EXTENSIONS="$HOME/.cache/dracarys/extensoes"
cd src/agentes
mhl lint . && mhl test .
mhl extension doctor
env -i PATH="$PATH" HOME="$HOME" mhl run drogon/validar.mh --env-file /dev/null; echo "exit=$?"
```

## Fora do escopo e pendências
- Os fluxos de cada agente começam a partir da Fase 04.
- A validação na partida em `mhl serve a2a` é feita por `validar.mh` antes do servidor (Fase 07).
- No Windows (`pwsh` e `--env-file NUL`), o código é escrito aqui e homologado na Fase 11.
