# Dracarys: instruções para agentes

O Dracarys executa automações .NET legadas de um monorepo no GitHub. Ele abre issues quando uma execução falha, prepara correções por IA para revisão humana e porta automações legadas para o .NET moderno no Linux, entregando a migração em um pull request para validação humana. A arquitetura e os requisitos estão em `doc/solucao.md`.

## Fontes de verdade
- `doc/`: a especificação.
  - `solucao.md` traz a arquitetura e os requisitos.
  - `openapi.yaml` traz o contrato HTTP.
  - `cenarios-de-teste.md` e `fixtures-de-teste.md` são o critério de aceite.
  - `comunicacao-a2a.md` trata das notificações entre agentes.
  - `glossario.md` traz os nomes em inglês do código e dos contratos.
- `specs/plano.md`: o desenho e as decisões já tomadas. Consulte antes de escolher uma abordagem.
- `specs/fase-XX-*/spec.md`: entregas (`Fxx-Eyy`), tarefas (`Fxx-Tyy`) e critérios de aceite (`Fxx-CAyy`) de cada fase.
- `specs/progresso.md`: o estado atual de cada fase. É o primeiro arquivo a ler em qualquer sessão de trabalho.

O código parte apenas dessas fontes e das skills MHL em `.claude/skills/`. O projeto `~/dev/dracarys-old` está fora do escopo: seu código e seus achados não são usados.

## Ciclo de trabalho
1. **Situe-se.** Leia `specs/progresso.md` e o `spec.md` da fase em andamento. A próxima tarefa é a primeira `Fxx-Tyy` sem `[x]` cujas dependências estão concluídas.
2. **Implemente** a tarefa no caminho que a entrega indica, em `src/`.
3. **Verifique.** Rode os comandos da seção "Verificação" do spec que tocam a tarefa. A tarefa está pronta quando eles passam.
4. **Registre o avanço.**
   - Marque `[x]` na tarefa do spec.
   - Em `specs/progresso.md`, atualize a linha da fase no resumo e acrescente uma linha ao registro com o ID e a evidência (comando, teste ou arquivo).
   - Nenhum avanço fica sem registro.
5. **Feche a fase** só quando todos os `Fxx-CAyy` tiverem evidência reproduzível no registro. Então mude a situação para `concluída`.

Pare e consulte o usuário quando:
- um resultado contrariar `specs/plano.md`;
- uma tarefa depender de uma decisão marcada como provisória;
- uma limitação do MHL impedir um requisito.

Registre o caso em "Bloqueios e decisões" do `progresso.md`. A limitação do MHL também vira uma solicitação em `doc/solicitacoes-mhl/`, no formato da seção "Limitações do MHL" da `solucao.md`, e o requisito fica pendente. A solicitação entra no controle `doc/solicitacoes-mhl/README.md`, que descreve como abrir e como dar baixa; a resolvida vai para `doc/solicitacoes-mhl/resolvidas/`.

## Regras de implementação
- **Linguagens.**
  - API HTTP: C# com ASP.NET Core Minimal APIs em .NET 11, em `src/api/`.
  - Todo o resto do código próprio (agentes, workflows, instalação, operação e empacotamento): MHL, em `src/agents/`.
  - Dublês de teste que servem HTTP: C#, em `src/tests/`.
- **Estrutura de `src/agents/<agente>/`.** A raiz guarda só as entradas, ou seja, o que `mhl run` ou `mhl serve` inicia, além do `schema.sql` e do `README.md`, que diz quem roda cada entrada. As tools ficam em `lib/` e os testes em `tests/`. O `common/` segue o mesmo padrão. Toda entrada nova entra no README do agente e no índice `src/agents/README.md`.
- **MHL 3.5.1**, conferido por `mhl version`, com o `mhl.data.sqlite` 1.0.1 da `packages-v1.4.0` fixado em `src/deployment/extensions.pin.json`.
  - Um `.mh` está pronto quando `mhl lint` imprime `No problems found.` e `mhl test` sai com 0.
  - Antes de um `mhl run` real, rode `--dry-run`.
- **Credenciais.** São lidas com `env(nome, sensitive: true)` no ponto de uso, dentro de uma `tool`. Ficam fora de `var`, `const`, `mem` e entradas de workflow, porque o checkpoint grava esses valores em claro. Também ficam fora de argv e de logs. Os processos filhos passam pelo `Shell`, que remove as credenciais do ambiente, salvo a que a chamada declara precisar.
- **Bancos.** Cada agente usa só o próprio SQLite, e a API usa só o do Drogon. Os agentes de longa duração são `loop workflow`, guardam o estado durável no SQLite e rodam sem `--resume`.
- **Pull requests.** Só o Three-Eyed Raven abre PRs. Os demais agentes o notificam por A2A.
- **Idioma.** O código é escrito em inglês, para dar visibilidade internacional ao projeto (decisão do usuário de 2026-12-06).
  - **Em inglês:** tudo o que está em `src/`, ou seja, identificadores, nomes de arquivos e pastas, comentários, testes, mensagens de log e de erro, tabelas, colunas e valores do SQLite e variáveis de ambiente, e também `README.md` e `VARIABLES.md`. Também os contratos: a API HTTP, os códigos de falha, as skills A2A, as labels, as refs e o contrato da automação.
  - **Em português:** a prosa de `doc/` e de `specs/`, o `progresso.md` e as mensagens ao usuário. Esses textos citam os nomes em inglês.
  - **Glossário:** `doc/glossario.md` é a fonte única da correspondência entre os nomes. Um nome novo de contrato (variável, coluna, código, rota, skill, label ou ref) entra lá antes de ser usado.
  - Os nomes dos agentes (Drogon, Three-Eyed Raven, Gendry, Samwell Tarly) não mudam.
- **Git.** Commit e push só quando o usuário pedir.
