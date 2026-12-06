# Solicitações ao MHL

Controle das limitações do MHL que o Dracarys encontrou e levou aos mantenedores. Cada solicitação segue o formato da seção "Limitações do MHL" da [`solucao.md`](../solucao.md): impacto no projeto, versão testada, passos, comportamento observado e esperado, e critérios de aceite. O rascunho da issue, em inglês, acompanha cada uma.

## Organização
- `<tema>.md` nesta pasta: solicitação **aberta**. O rascunho da issue fica em `issues/`.
- `resolvidas/<tema>.md`: solicitação **resolvida**, com a versão do MHL ou do pacote que a resolveu. O rascunho fica em `resolvidas/issues/`.

## Controle

Resumo: 7 solicitações, 6 resolvidas e 1 aberta (atualizado em 2026-12-06).

| Nº | Solicitação | Tipo | Observada em | Aberta em | Situação | Resolvida em | Verificação |
|---|---|---|---|---|---|---|---|
| 1 | [Uma conexão por declaração no SQLite](resolvidas/sqlite-um-banco-por-processo.md) · [issue](resolvidas/issues/01-sqlite-shared-connection.md) | defeito | `mhl.data.sqlite` 1.0.0 | 2026-12-05 | resolvida | `mhl.data.sqlite` 1.0.1 (`packages-v1.1.1`), 2026-12-06 | critérios 1 a 4 no macOS e no Linux |
| 2 | [Ambiente do processo filho](resolvidas/ambiente-do-processo-filho.md) · [issue](resolvidas/issues/02-child-process-environment.md) | recurso | MHL 3.0.0 | 2026-12-05 | resolvida | MHL 3.1.0, 2026-12-06 | critérios 1 a 3 no macOS; o 4 (Windows) fica para a Fase 11 |
| 3 | [Resultado por comando no timeout do `cmd.exec_all`](resolvidas/timeout-no-exec-all.md) · [issue](resolvidas/issues/03-exec-all-timeout-per-item.md) | recurso | MHL 3.0.0 | 2026-12-05 | resolvida | MHL 3.1.0, 2026-12-06 | critérios 1 a 3 no macOS; o 4 (Windows) fica para a Fase 11 |
| 4 | [`context.principal` no A2A](resolvidas/principal-no-a2a.md) · [issue](resolvidas/issues/04-a2a-principal-empty.md) | defeito | MHL 3.0.0 | 2026-12-05 | resolvida | MHL 3.1.0, 2026-12-06 | critérios 1 a 4 no macOS |
| 5 | [Conversão de fuso horário em `time.*`](resolvidas/fuso-horario.md) · [issue](resolvidas/issues/05-time-zone-conversion.md) | recurso | MHL 3.0.0 | 2026-12-05 | resolvida | MHL 3.1.0, 2026-12-06 | critérios 1 a 4 no macOS e no Linux sem `tzdata`; Windows na Fase 11 |
| 6 | [Regra de mascaramento e marcação explícita de segredos](resolvidas/mascaramento-de-segredos.md) · [issue](resolvidas/issues/06-secret-redaction.md) | documentação e recurso | MHL 3.0.0 | 2026-12-06 | resolvida | MHL 3.1.0, 2026-12-06 | critérios 1 a 4 no macOS |
| 7 | [`sensitive: true` em valor vazio ou curto](sensivel-em-valor-curto.md) · [issue](issues/07-sensitive-blank-value.md) | defeito | MHL 3.1.0 | 2026-12-06 | **aberta** | — | contorno no projeto: `Config.env_value` só marca como segredo um valor que não está em branco |

- **Verificação.** As sondas e as saídas estão na [verificação do MHL 3.1.0](../investigacao-mhl-3.md#verificação-do-mhl-310-e-do-mhldatasqlite-101) e em [`specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.1.0/`](../../specs/fase-00-testes-iniciais-mhl/sondas/mhl-3.1.0/).
- **Issues no GitHub.** Nenhuma solicitação foi aberta como issue em `mh-language/mhl-core-runtime`: as seis resolvidas foram corrigidas direto no código do MHL. Os rascunhos ficam como registro. Ao abrir uma issue, anote o número na solicitação e aqui.

## Ciclo de uma solicitação
1. **Abrir.**
   - Escreva `<tema>.md` nesta pasta, começando por `**Situação.** Aberta em <data>.`, e o rascunho `issues/<nº>-<slug>.md`.
   - Acrescente a linha na tabela, com a situação `aberta`.
   - Registre o caso em "Bloqueios e decisões" do [`progresso.md`](../../specs/progresso.md).
2. **Enviar.** Para abrir a issue, o título é a linha `#` do rascunho, e o corpo é o restante, sem o comentário da primeira linha:
   ```sh
   f=issues/07-sensitive-blank-value.md
   gh issue create -R mh-language/mhl-core-runtime \
     --title "$(sed -n 's/^# //p' "$f" | head -1)" \
     --body "$(sed '1,/^# /d' "$f")"
   ```
3. **Resolver.**
   - Quando uma versão do MHL ou de um pacote atender os critérios de aceite, confira com uma sonda e registre a verificação na [investigação](../investigacao-mhl-3.md).
   - Troque a situação para `Resolvida no <versão> (<data>)`.
   - Mova a solicitação para `resolvidas/` e o rascunho para `resolvidas/issues/`, com `git mv`, e corrija os links relativos (um nível a mais).
   - Atualize a linha da tabela e o resumo.
