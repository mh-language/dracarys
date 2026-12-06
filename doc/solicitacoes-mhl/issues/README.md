# Rascunhos das issues para o MHL

Rascunhos em inglês das solicitações desta pasta, para abrir em `mh-language/mhl-core-runtime`. Ficam em inglês porque o público são os mantenedores do MHL. A fonte de cada um é a solicitação em português, que segue o formato da seção "Limitações do MHL" da `solucao.md`. As reproduções foram executadas com o MHL 3.0.0 em 2026-12-06. As seis foram atendidas no MHL 3.1.0 e na release `packages-v1.1.1`, também em 2026-12-06; os rascunhos ficam como registro.

| Ordem | Rascunho | Solicitação | Tipo |
|---|---|---|---|
| 1 | [01-sqlite-shared-connection.md](01-sqlite-shared-connection.md) | [sqlite-um-banco-por-processo.md](../sqlite-um-banco-por-processo.md) | defeito |
| 2 | [02-child-process-environment.md](02-child-process-environment.md) | [ambiente-do-processo-filho.md](../ambiente-do-processo-filho.md) | recurso |
| 3 | [03-exec-all-timeout-per-item.md](03-exec-all-timeout-per-item.md) | [timeout-no-exec-all.md](../timeout-no-exec-all.md) | recurso |
| 4 | [04-a2a-principal-empty.md](04-a2a-principal-empty.md) | [principal-no-a2a.md](../principal-no-a2a.md) | defeito |
| 5 | [05-time-zone-conversion.md](05-time-zone-conversion.md) | [fuso-horario.md](../fuso-horario.md) | recurso |
| 6 | [06-secret-redaction.md](06-secret-redaction.md) | [mascaramento-de-segredos.md](../mascaramento-de-segredos.md) | documentação e recurso |
| 7 | [07-sensitive-blank-value.md](07-sensitive-blank-value.md) | [sensivel-em-valor-curto.md](../sensivel-em-valor-curto.md) | defeito (MHL 3.1.0, aberta) |

Para abrir uma issue, o título é a linha `#` do rascunho, e o corpo é o restante, sem o comentário da primeira linha:
```sh
f=01-sqlite-shared-connection.md
gh issue create -R mh-language/mhl-core-runtime \
  --title "$(sed -n 's/^# //p' "$f" | head -1)" \
  --body "$(sed '1,/^# /d' "$f")"
```
Depois de abrir, anote o número da issue na solicitação correspondente.
