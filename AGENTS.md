# Dracarys: instruções para agentes

O Dracarys executa automações .NET legadas de um monorepo no GitHub. Ele abre issues quando uma execução falha, prepara correções por IA para revisão humana e migra automações .NET Framework para .NET moderno. A arquitetura e os requisitos estão em `doc/solucao.md`.

## Fontes de verdade
- `doc/`: a especificação.
  - `solucao.md` traz a arquitetura e os requisitos.
  - `openapi.yaml` traz o contrato HTTP.
  - `cenarios-de-teste.md` e `fixtures-de-teste.md` são o critério de aceite.
  - `comunicacao-a2a.md` trata das notificações entre agentes.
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

Registre o caso em "Bloqueios e decisões" do `progresso.md`. A limitação do MHL também vira uma solicitação em `doc/solicitacoes-mhl/`, no formato da seção "Limitações do MHL" da `solucao.md`, e o requisito fica pendente.

## Regras de implementação
- **Linguagens.**
  - API HTTP: C# com ASP.NET Core Minimal APIs em .NET 11, em `src/api/`.
  - Todo o resto do código próprio (agentes, workflows, instalação, operação e empacotamento): MHL, em `src/agentes/`.
  - Dublês de teste que servem HTTP: C#, em `src/testes/`.
- **MHL 3.0.0**, conferido por `mhl version`.
  - Um `.mh` está pronto quando `mhl lint` imprime `No problems found.` e `mhl test` sai com 0.
  - Antes de um `mhl run` real, rode `--dry-run`.
- **Credenciais.** São lidas com `env()` no ponto de uso, dentro de uma `tool`. Ficam fora de `var`, `const`, `mem` e entradas de workflow, porque o checkpoint grava esses valores em claro. Também ficam fora de argv e de logs.
- **Bancos.** Cada agente usa só o próprio SQLite, e a API usa só o do Drogon. Os agentes de longa duração são `loop workflow`, guardam o estado durável no SQLite e rodam sem `--resume`.
- **Pull requests.** Só o Three-Eyed Raven abre PRs. Os demais agentes o notificam por A2A.
- **Idioma.** Documentação, specs, mensagens ao usuário e nomes de domínio em português, como em `doc/`.
- **Git.** Commit e push só quando o usuário pedir.
