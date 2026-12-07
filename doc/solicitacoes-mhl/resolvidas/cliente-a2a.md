# Solicitação: o cliente `mhl.a2a` deve chamar skills tipadas, enviar sem esperar a tarefa e expor o código do erro

**Situação.** Resolvida no `mhl.a2a` 1.1.0 (`packages-v1.2.0`), com o MHL 3.2.0 (2026-12-07). O `send` aceita `skill:`, `input:`, `wait: false` e `on_error: "result"`, e o `mhl serve a2a` do 3.2.0 devolve a saída também como dado (`data`). Os critérios 1 a 4 foram verificados. Duas ressalvas para a adoção:
- o MHL 3.2.0 ainda lista a `packages-v1.1.1`, então o 1.1.0 só se instala com `--allow-unofficial`, e o lock o marca como `"unofficial": true` até a próxima release da linguagem;
- cada requisição tem um timeout fixo de 60 s, sem propriedade para configurá-lo.

[Verificação](../../investigacao-mhl-3.md#verificação-do-mhl-320-e-do-mhla2a-110). Aberta em 2026-12-06, quando o projeto passou a usar o cliente próprio `src/agents/common/a2a.mh` como contorno (F07-E03).

**Versão testada.**
- MHL 3.1.0 (`mhl version`) e `mhl.a2a` 1.0.0, de `packages-v1.1.0`, instalado com `mhl extension install mhl.a2a`. Rodada em macOS 26.6.2 arm64.
- Sonda: [`specs/fase-00-testes-iniciais-mhl/sondas/mhl-a2a-1.0.0/`](../../../specs/fase-00-testes-iniciais-mhl/sondas/mhl-a2a-1.0.0/).

**Impacto no projeto.** O Drogon, o Gendry e o Samwell notificam o Three-Eyed Raven por A2A. O Raven serve workflows tipados com `mhl serve a2a`, como `RegisterIssue` e `OpenPullRequest`, um servidor por remetente. O cliente oficial não serve para essas chamadas, por três motivos:

1. **Não chama uma skill tipada.** O `send(message, context?)` manda só uma parte de texto. O `mhl serve a2a` escolhe a skill por `message.metadata.skill` e lê a entrada de `message.metadata.input`; o próprio Agent Card diz "Pass inputs as message.metadata.input".
   - Com uma skill de entradas obrigatórias, o `send` recebe -32602.
   - Com duas skills no mesmo servidor, qualquer `send` recebe "message.metadata.skill is required".
2. **Sempre espera a tarefa terminar.** O `send` manda `configuration.blocking: true` e consulta `tasks/get` até o fim, por até `poll_timeout` (120 s por padrão). Não há como obter o id da tarefa sem esperar. As entregas do Dracarys são duráveis: gravam o id da tarefa logo depois do `message/send` e o consultam nas voltas seguintes do loop. Assim, o Drogon, que roda o tempo todo, não fica preso, e uma entrega sobrevive ao reinício dos dois lados.
3. **O erro chega só como texto.** A falha vira exceção, e `catch (e)` recebe texto: `a2a: call "tasks/get" to agent "Raven" failed: task "…" not found (code -32001)`. As entregas tratam cada código de um jeito, e com o pacote seria preciso extrair o código desse texto:
   - 401: a entrega fica segurada até a próxima partida;
   - -32602: recusa definitiva;
   - -32001: a tarefa se perdeu, então o remetente reenvia com o mesmo id;
   - 0, falha de rede: backoff.

O pacote guarda o código em `a2aError.Code`, mas ele não chega ao programa MHL.

**Passos para reproduzir.** Os arquivos completos estão na sonda.

```mh
// server/Register.mh, servido com: MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18799 .
workflow Register {
    input notification_id: string
    input issue_number: number
    var answer = {status: ""}
    step Answer {
        time.sleep(3s)
        answer = {status: "registered", issue: issue_number}
    }
    output: answer
}
```
```mh
// client/probe.mh, com mhl.a2a 1.0.0 instalado no projeto
extension a2a Raven {
    url: env("PROBE_URL")
    headers: { "Authorization": "Bearer " + env("PROBE_TOKEN", sensitive: true) }
}
workflow Probe {
    step TextSend {
        try { log("${Raven.send("Register")}") } catch (e) { log("send error: ${e}") }
    }
    step UnknownTask {
        try { Raven.get_task("00000000-0000-0000-0000-000000000000") } catch (e) { log("is_string=${is_string(e)} code=${e?.code}") }
    }
}
```

**Comportamento observado.**
```text
send error: Raven.send: a2a: call "message/send" to agent "Raven" failed: invalid inputs for "Register": missing required input "issue_number", "notification_id" (declared: "issue_number", "notification_id") (code -32602)
is_string=true code=null
```
- Com duas skills no servidor: `failed: message.metadata.skill is required; skills: Register, Wait (code -32602)`.
- Com uma skill sem entradas obrigatórias que leva 3 s, o `send` só volta depois de 3 s, com `state=completed`.
- Com o token errado: `failed: HTTP 401 Unauthorized (code 401)`, de novo só como texto.

**Comportamento esperado.**
1. **Skill e entrada tipada no `send`.** O `send` aceita metadados da mensagem, ou a skill e a entrada diretamente, e os manda em `message.metadata`. Por exemplo: `Raven.send("RegisterIssue", metadata: {skill: "RegisterIssue", input: {…}})`, ou `Raven.send(skill: "RegisterIssue", input: {…})`.
2. **Envio sem espera.** Uma opção do `send`, por exemplo `wait: false`, ou um método `submit(...)`, devolve a tarefa logo depois do `message/send`, com `task_id` e `state`, sem consultar `tasks/get`. O acompanhamento continua pelo `get_task(id)`, que já existe.
3. **Erro com código.** O programa MHL obtém o código da falha sem extraí-lo do texto. Duas formas possíveis:
   - uma opção que devolve a falha como valor, por exemplo `{kind: "error", method, code, http_status, message}`;
   - um valor de exceção com campos `code` e `method`.
   
   O `code` é o código JSON-RPC, o status HTTP ou 0 numa falha de rede, como o `a2aError.Code` de hoje.

**Critérios de aceite.**
1. Contra um `mhl serve a2a` com as skills `Register` (entradas obrigatórias) e `Wait`, um `send` com a skill `Register` e a entrada `{notification_id: "n-1", issue_number: 42}` completa a tarefa com a saída tipada `{status: "registered", issue: 42}`.
2. Contra a skill `Wait`, que leva 3 s, o envio sem espera volta em menos de 1 s com um `task_id` e o estado `submitted` ou `working`. Um `get_task(task_id)` depois de 3 s devolve `completed` com a saída.
3. Para `get_task` de uma tarefa desconhecida, para um token errado e para um servidor fora do ar, o programa MHL lê os códigos -32001, 401 e 0 sem interpretar texto.
4. O `send` de hoje, só com texto e com espera, continua igual, e o token do cabeçalho continua mascarado em toda saída.

Quando os critérios 1 a 3 forem atendidos, o `common/a2a.mh` pode ser trocado pelo pacote, com o pacote fixado em `src/deployment/extensions.pin.json`, como o `mhl.data.sqlite`.
