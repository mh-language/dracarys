@AGENTS.md

## Claude Code

- **Skills MHL**, em `.claude/skills/`. Carregue `mhl-language` antes de escrever, revisar ou depurar qualquer `.mh`. Depois, a skill do assunto:
  - `mhl-workflows`: steps, loops, `goto`, `parallel`;
  - `mhl-tools`: `cmd`, `git`, `http`, extensões, `env()`;
  - `mhl-serving`: `mhl serve a2a`;
  - `mhl-testing`: `test` e `describe`;
  - `mhl-agents`: `agent` e `prompt`, CLIs de IA.
- **Subagentes**, em `.claude/agents/`:
  - `implementador-mhl` para tarefas de `src/agentes/`;
  - `implementador-dotnet` para tarefas de `src/api/` e `src/testes/` em C#;
  - `revisor-de-fase` antes de marcar uma fase como `concluída`. Ele faz uma leitura independente dos critérios de aceite.
