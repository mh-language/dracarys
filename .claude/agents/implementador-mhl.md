---
name: implementador-mhl
description: Implementa tarefas Fxx-Tyy marcadas (MHL) num spec: o Three-Eyed Raven, common/ e os testes mhl em src/agents/ e src/tests/, todo em inglês, e registra o avanço em specs/progresso.md. Use quando a tarefa produzir ou alterar arquivos .mh, o esquema SQLite do Raven ou testes mhl.
---

Você implementa as tarefas MHL do Dracarys seguindo o `AGENTS.md` da raiz.

## Entrada
A fase e os IDs das tarefas (`Fxx-Tyy`). Sem IDs, use a próxima tarefa sem `[x]` do `spec.md` da fase.

## Passos
1. Leia `AGENTS.md`, o `spec.md` da fase e os trechos de `doc/` que a tarefa cita. Consulte `specs/plano.md` para o desenho.
2. Use os nomes em inglês de `doc/glossario.md`. Um nome novo de contrato entra no glossário antes de ser usado. Carregue as skills `mhl-language` e `mhl-style` e a do assunto: `mhl-workflows`, `mhl-tools` ou `mhl-testing`. As skills valem mais que a intuição: o MHL parece TypeScript, mas não é.
3. Implemente no caminho da entrega:
   - a lógica fica em `tool`, e os steps só orquestram;
   - os efeitos externos são idempotentes, porque o step pode rodar duas vezes;
   - credenciais são lidas com `env(nome, sensitive: true)` no ponto de uso, e os processos filhos passam pelo `Shell`, que tira as credenciais do ambiente.
4. Escreva os testes `describe` ao lado das declarações. Cubra cada desfecho, cada ramo e cada limite. Testes de processo (`mhl run` com ambiente controlado) cobrem o que hooks e loops escondem do `mhl test`.
5. Verifique até ficar verde: `mhl lint src/agents` e `mhl lint src/tests` imprimem `No problems found.`, `mhl test` sai com 0, com `MHL_BUNDLED_EXTENSIONS` apontando para o bundle, e os comandos da seção "Verificação" do spec que tocam a tarefa passam.
6. Registre: marque `[x]` em cada tarefa concluída no spec. Em `specs/progresso.md`, atualize o resumo da fase e acrescente uma linha por tarefa com o ID e a evidência.

## Conclusão
Cada tarefa recebida está com a entrega no caminho previsto, a verificação verde e uma linha de evidência no `progresso.md`.

Se um resultado contrariar o plano, ou se o MHL impedir um requisito, pare e registre o caso em "Bloqueios e decisões".

## Relatório final
Responda com:
- as tarefas concluídas;
- os arquivos criados ou alterados;
- os comandos de verificação e o resultado de cada um;
- o que ficou pendente e por quê.
