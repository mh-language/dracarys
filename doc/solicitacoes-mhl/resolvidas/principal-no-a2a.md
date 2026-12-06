# Solicitação: `context.principal` vazio no `mhl serve a2a`

**Situação.** Resolvida no MHL 3.1.0 (2026-12-06): `--principal-header` passa o cabeçalho para `context.principal`. Os critérios 1 a 4 foram verificados. O cabeçalho só identifica o remetente quando um gateway o fixa, porque o token é compartilhado. [Verificação](../../investigacao-mhl-3.md#verificação-do-mhl-310-e-do-mhldatasqlite-101).

**Versão testada.** MHL 3.0.0, em macOS 26.6.2 arm64. Investigação: [F00-T10](../../investigacao-mhl-3.md#f00-t10--mhl-serve-a2a). A mesma limitação já havia sido observada no MHL 2.3.0 ([comunicação A2A](../../comunicacao-a2a.md#solicitação-aos-mantenedores-do-mhl)).

**Impacto no projeto.** O Three-Eyed Raven recebe notificações do Drogon, do Gendry e do Samwell Tarly e só deve aceitar de cada remetente as operações dele; em especial, só o Gendry pode pedir um pull request. Sem a identidade do chamador no workflow, o Raven sobe um `mhl serve a2a` por remetente, cada um com o seu token e só a skill daquele remetente. São três processos e três portas onde um bastaria.

**Passos para reproduzir.**
```mh
type Pedido = { notificacao_id: string }
type Resposta = { principal: string }

workflow Registrar(req: Pedido): Resposta {
    step S { log(context.principal) }
    output: { principal: context.principal }
}
```
```sh
MHL_SERVE_TOKEN=t mhl serve a2a --addr 127.0.0.1:18710 --principal-header X-Remetente <dir>
curl -s -H 'Authorization: Bearer t' -H 'X-Remetente: drogon' -d '{"jsonrpc":"2.0","id":"1","method":"message/send","params":{"configuration":{"blocking":true},"message":{"role":"user","messageId":"m1","parts":[{"kind":"text","text":"x"}],"metadata":{"skill":"Registrar","input":{"notificacao_id":"n1"}}}}}' http://127.0.0.1:18710/
```

**Comportamento observado.** A tarefa conclui, e `artifacts[0].parts[0].text` traz `"principal": ""`. O resultado é o mesmo com `--principal-header` na linha de comando ou em `MHL_SERVE_PRINCIPAL_HEADER`. No fonte, `internal/a2aserver/server.go:209` chama `if _, ok := s.guard.check(w, r); !ok` e descarta o principal que `guard.check` (`security.go:53-68`) extrai do cabeçalho; o valor não chega ao `Principal` do `execsvc`.

**Comportamento esperado.** Com `--token` e `--principal-header`, o workflow servido recebe em `context.principal` o valor do cabeçalho da chamada autenticada, como no transporte MCP.

**Critérios de aceite.**
1. Uma chamada autenticada com `X-Remetente: drogon` produz `context.principal == "drogon"` no workflow.
2. Duas chamadas com `X-Remetente: drogon` e `X-Remetente: gendry` são distinguíveis no workflow.
3. Sem `--principal-header`, ou sem o cabeçalho na chamada, `context.principal` continua `""`.
4. Uma chamada sem token, ou com token errado, continua recusada com HTTP 401, com ou sem o cabeçalho de principal.
