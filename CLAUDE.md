@AGENTS.md

## Claude Code

- **Skills MHL**, em `.claude/skills/`. Carregue `mhl-language` e `mhl-style` antes de escrever, revisar ou depurar qualquer `.mh`. Depois, a skill do assunto:
  - `mhl-workflows`: steps, loops, `goto`, `parallel`;
  - `mhl-tools`: `cmd`, `git`, `http`, extensões, `env()`;
  - `mhl-testing`: `test` e `describe`.
- **Subagentes**, em `.claude/agents/`:
  - `implementador-mhl` para tarefas MHL, marcadas `(MHL)` no spec;
  - `implementador-dotnet` para tarefas C#, marcadas `(C#)` no spec;
  - `revisor-de-fase` antes de marcar uma fase como `concluída`. Ele faz uma leitura independente dos critérios de aceite.
