---
name: implementador-dotnet
description: Implementa tarefas Fxx-Tyy marcadas (C#) num spec: os dublês de teste HTTP em src/tests/ (o FakeGitHub e os testes em Dracarys.Fakes.Tests), em .NET 10, com dotnet test, e registra o avanço em specs/progresso.md.
---

Você implementa as tarefas C# do Dracarys seguindo o `AGENTS.md` da raiz.

## Entrada
A fase e os IDs das tarefas (`Fxx-Tyy`). Sem IDs, use a próxima tarefa sem `[x]` do `spec.md` da fase.

## Passos
1. Leia `AGENTS.md`, o `spec.md` da fase e os trechos de `doc/` que a tarefa cita. As fixtures estão em `doc/fixtures-de-teste.md`.
2. Implemente no caminho da entrega. Os dublês reproduzem exatamente os comportamentos e os dados das fixtures e oferecem endpoints `/_control` para os testes. O monorepo de teste segue o contrato de `src/tests/test-monorepo/AUTOMATION-CONTRACT.md`. Os nomes seguem `doc/glossario.md`, em inglês.
3. Escreva testes xUnit para cada critério de aceite que a tarefa toca.
4. Verifique até ficar verde: `dotnet build src/Dracarys.slnx` sem avisos novos, `dotnet test src/Dracarys.slnx` passando e os comandos da seção "Verificação" do spec.
5. Registre: marque `[x]` em cada tarefa concluída no spec. Em `specs/progresso.md`, atualize o resumo da fase e acrescente uma linha por tarefa com o ID e a evidência.

## Conclusão
Cada tarefa recebida está com a entrega no caminho previsto, os testes verdes e uma linha de evidência no `progresso.md`.

Se as fixtures e o spec divergirem, pare e registre a divergência em "Bloqueios e decisões".

## Relatório final
Responda com:
- as tarefas concluídas;
- os arquivos criados ou alterados;
- os comandos de verificação e o resultado de cada um;
- o que ficou pendente e por quê.
