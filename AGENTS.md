# Dracarys: instruções para agentes

O Dracarys organiza um monorepo de automações .NET legadas no GitHub. Nesta etapa, o único agente é o Three-Eyed Raven. Ele sincroniza o monorepo e classifica as automações pendentes de `automation/<id>/`, entregando a classificação num pull request para revisão humana. O escopo cresce conforme a demanda do usuário.

## Fontes de verdade
- `doc/`: a especificação.
  - `solucao.md` traz o comportamento, o contrato e as regras de classificação.
  - `cenarios-de-teste.md` e `fixtures-de-teste.md` são o critério de aceite.
  - `glossario.md` traz os nomes em inglês do código e dos contratos.
- `specs/plano.md`: o desenho técnico e as decisões já tomadas. Consulte antes de escolher uma abordagem.
- `specs/fase-XX-*/spec.md`: entregas (`Fxx-Eyy`), tarefas (`Fxx-Tyy`) e critérios de aceite (`Fxx-CAyy`) de cada fase.
- `specs/progresso.md`: o estado atual de cada fase. É o primeiro arquivo a ler em qualquer sessão de trabalho.

O código parte dessas fontes e das skills MHL em `.claude/skills/`. `~/dev/dracarys-backup` guarda o escopo anterior (fases 00 a 12): reaproveite código de lá quando uma tarefa pedir, sempre pelo spec. `~/dev/dracarys-old` fica fora do escopo.

## Ciclo de trabalho
1. **Situe-se.** Leia `specs/progresso.md` e o `spec.md` da fase em andamento. A próxima tarefa é a primeira `Fxx-Tyy` sem `[x]` cujas dependências estão concluídas.
2. **Implemente** a tarefa no caminho que a entrega indica, em `src/`.
3. **Verifique.** Rode os comandos da seção "Verificação" do spec que tocam a tarefa. A tarefa está pronta quando eles passam.
4. **Registre o avanço.**
   - Marque `[x]` na tarefa do spec.
   - Em `specs/progresso.md`, atualize a linha da fase no resumo e acrescente uma linha ao registro com o ID e a evidência (comando, teste ou arquivo).
5. **Feche a fase** só quando todos os `Fxx-CAyy` tiverem evidência reproduzível no registro. Então mude a situação para `concluída`.

Pare e consulte o usuário quando:
- um resultado contrariar `specs/plano.md`;
- uma tarefa depender de uma decisão marcada como provisória;
- uma limitação do MHL impedir um requisito.

Registre o caso em "Bloqueios e decisões" do `progresso.md`. Uma limitação do MHL também vira uma solicitação em `doc/solicitacoes-mhl/`: o problema, a reprodução mínima, o efeito no requisito e o contorno, se houver. O requisito fica pendente até a resposta.

## Regras de implementação
- **Linguagens.**
  - O Raven, as ferramentas comuns e os testes MHL: MHL, em `src/agents/`.
  - Os dublês de teste que servem HTTP: C# (.NET 10), em `src/tests/`.
- **Estrutura de `src/agents/raven/`.**
  - A raiz guarda só as entradas, ou seja, o que `mhl run` inicia, além do `schema.sql` e do `README.md`, que diz quem roda cada entrada.
  - As tools ficam em `lib/` e os testes em `tests/`. O `common/` segue o mesmo padrão.
  - Toda entrada nova entra no README do Raven e no índice `src/agents/README.md`.
- **MHL 3.5.1**, conferido por `mhl version`, com o `mhl.data.sqlite` 1.0.1 da `packages-v1.4.0` fixado em `src/deployment/extensions.pin.json`.
  - Os testes que usam o banco precisam de `MHL_BUNDLED_EXTENSIONS`, conforme `src/agents/README.md`.
  - Um `.mh` está pronto quando `mhl lint` imprime `No problems found.` e `mhl test` sai com 0.
  - Antes de um `mhl run` real, rode `--dry-run`.
- **Credenciais.**
  - São lidas com `env(nome, sensitive: true)` no ponto de uso, dentro de uma `tool`. Ficam fora de `var`, `const`, `mem` e entradas de workflow, porque o checkpoint grava esses valores em claro.
  - Também ficam fora de argv e de logs.
  - Os processos filhos passam pelo `Shell`, que remove as credenciais do ambiente, salvo a que a chamada declara precisar.
- **Banco.** O Raven guarda o estado durável no próprio SQLite e roda como `loop workflow`, sem `--resume`.
- **Monorepo.** Toda mudança no monorepo chega por pull request aberto pelo Raven. A branch monitorada só recebe o merge feito por uma pessoa.
- **Idioma.** O código é escrito em inglês, para dar visibilidade internacional ao projeto (decisão do usuário de 2026-12-06).
  - **Em inglês:** tudo o que está em `src/`, ou seja, identificadores, nomes de arquivos e pastas, comentários, testes, mensagens de log e de erro, tabelas, colunas e valores do SQLite e variáveis de ambiente, e também `README.md`, `VARIABLES.md` e `AUTOMATION-CONTRACT.md`. Também os contratos: arquivos e campos do monorepo, códigos, branches, refs e o texto do pull request.
  - **Em português:** a prosa de `doc/` e de `specs/`, o `progresso.md` e as mensagens ao usuário. Esses textos citam os nomes em inglês.
  - **Glossário:** `doc/glossario.md` é a fonte única da correspondência entre os nomes. Um nome novo de contrato (variável, tabela, coluna, código, branch, ref, arquivo ou campo) entra lá antes de ser usado.
  - O nome do agente, Three-Eyed Raven, não muda.
- **Git.** Commit e push só quando o usuário pedir.
