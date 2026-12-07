# Solicitação: o cliente `mhl.a2a` deve aceitar um prazo configurável para cada requisição e não mascarar a URL

**Situação.** Aberta em 2026-12-07. Nada está bloqueado. O projeto continua com o cliente próprio `src/agents/common/a2a.mh`, que já lê o prazo de cada chamada do ambiente. O `mhl.a2a` 1.1.0 resolveu a [solicitação 8](resolvidas/cliente-a2a.md). O prazo é o ponto que falta para trocar o cliente próprio pelo pacote, e a URL mascarada é um custo de diagnóstico, com contorno.

**Versão testada.**
- MHL 3.2.0 (`mhl version`) e `mhl.a2a` 1.1.0, de `packages-v1.2.0`, instalado pela URL e com `--allow-unofficial`. Rodada em macOS arm64.
- Sonda: [`specs/fase-00-testes-iniciais-mhl/sondas/mhl-a2a-1.1.0/`](../../specs/fase-00-testes-iniciais-mhl/sondas/mhl-a2a-1.1.0/).

**Impacto no projeto.** O Drogon notifica o Three-Eyed Raven por A2A dentro do loop principal. O prazo de cada chamada HTTP desse loop vem de `DROGON_HTTP_TIMEOUT`: para a API REST do GitHub e para o servidor A2A do Raven, tanto no `message/send` quanto no `tasks/get` ([`VARIABLES.md`](../../src/agents/VARIABLES.md)). O Gendry e o Samwell vão usar o mesmo cliente.

No `mhl.a2a` 1.1.0, o prazo de cada requisição é fixo em 60 s (`defaultTimeout`, em `client.go`), e a declaração não tem propriedade para mudá-lo. Com o pacote:
- um Raven que aceita a conexão e não responde prende o loop do Drogon por 60 s em cada chamada, qualquer que seja o `DROGON_HTTP_TIMEOUT`;
- os testes que simulam um Raven travado com um prazo curto passam a esperar 60 s por chamada;
- uma propriedade `timeout:` escrita na declaração é ignorada sem aviso, e o `mhl lint` também não a acusa.

A URL do Raven vem de `DROGON_RAVEN_URL`. Numa propriedade de extensão, um `env()` sem valor padrão é tratado como credencial, qualquer que seja a propriedade: a variável é recusada quando falta ou está em branco, e o valor é mascarado. Com `url: env("DROGON_RAVEN_URL")`:
- os erros de entrega mostram `Post "[REDACTED]"` no lugar da URL;
- todo texto posterior que contenha a URL, mesmo o escrito pelo programa, também sai como `[REDACTED]`.

O contorno é `url: env("DROGON_RAVEN_URL", default: "")`, que deixa a URL legível, mas tira a recusa automática: com a variável ausente, a chamada falha com `no url configured`. O Dracarys valida a URL na partida, então o contorno serve. Mesmo assim, é preciso escolher entre a recusa automática e uma URL legível, embora a URL não seja segredo.

**Passos para reproduzir.** Os arquivos completos estão na sonda.

```sh
sleep 200 | nc -l 127.0.0.1 18796 >/dev/null &   # aceita a conexão e nunca responde
```
```mh
// client/property.mh, com mhl.a2a 1.1.0 instalado no projeto; PROBE_TIMEOUT=2s
extension a2a Hang {
    url: env("HANG_URL")
    headers: { "Authorization": "Bearer " + env("PROBE_TOKEN", sensitive: true) }
    timeout: env("PROBE_TIMEOUT")
}
workflow PropertyProbe {
    step NoWait {
        var before = time.now()
        var r = Hang.send(skill: "Wait", wait: false, on_error: "result")
        log("after ${time.diff(time.now(), before)}s kind=${r.kind} reason=${r?.reason}")
    }
}
```

**Comportamento observado.**
```text
# hang.mh: a mesma chamada, sem a propriedade timeout
1 hang: after 60s kind=error reason=transport code=0 message=a2a: call "message/send" to agent "Hang" failed: request failed: Post "[REDACTED]": context deadline exceeded

# property.mh: com timeout: env("PROBE_TIMEOUT") e PROBE_TIMEOUT=2s; mhl lint → No problems found.
3 timeout property: after 60s kind=error reason=transport

# long.mh: wait: true e poll_timeout: 300s, contra uma skill de mhl serve a2a que leva 70 s
2 long skill: after 71s kind=task state=completed data={"status":"done"} reason=null code=null message=null

# urlmask.mh: url: env("PROBE_URL"), sem padrão, e nada escutando na porta
masked: a2a: call "message/send" to agent "Masked" failed: request failed: Post "[REDACTED]": dial tcp 127.0.0.1:18793: connect: connection refused
masked later text: calling [REDACTED] again        (o programa escreveu "calling http://127.0.0.1:18793/ again")

# urlplain.mh: url: env("PROBE_URL", default: "")
default: a2a: call "message/send" to agent "Plain" failed: request failed: Post "http://127.0.0.1:18793/": dial tcp 127.0.0.1:18793: connect: connection refused
later text: calling http://127.0.0.1:18793/ again

# urlblank.mh: o mesmo, com PROBE_URL ausente
Plain.send: a2a: call "message/send" to agent "Plain" failed: no url configured
```
- O prazo vale para cada requisição, e não para a espera inteira. O `send` com espera chega ao fim de uma skill de 70 s, porque o servidor responde ao `message/send` logo e o cliente acompanha a tarefa por `tasks/get`, até o `poll_timeout`.
- O pacote lê só `url`, `headers`, `poll_interval` e `poll_timeout`. Qualquer outra propriedade é descartada em silêncio (`configFrom`, em `ops.go`).
- O pacote já declara quais propriedades são sensíveis: `headers: object sensitive ["Authorization", "Proxy-Authorization", "Cookie"]`, no `extension.mh`. A `url` não está entre elas, mas o `env()` dela é tratado como credencial do mesmo jeito.

**Comportamento esperado.**
1. **Prazo na declaração.** Uma propriedade, por exemplo `timeout:`, define o prazo de cada requisição HTTP do pacote: Agent Card, `message/send`, `tasks/get` e `tasks/cancel`. Ela aceita um literal (`timeout: 10s`) ou um texto vindo de `env()` (`timeout: env("DROGON_HTTP_TIMEOUT")`), como o `poll_timeout` e o `timeout:` de `http.*` já aceitam. Sem ela, o prazo continua de 60 s.
2. **Prazo por chamada**, opcional. Um `timeout:` por nome em cada operação, que vale mais que o da declaração.
3. **Propriedade desconhecida.** Uma propriedade que o pacote não declara, como `timeout:` hoje ou um erro de digitação como `poll_timout:`, é acusada pelo `mhl lint` ou pela execução, em vez de ser ignorada.
4. **URL legível.** O `env()` de uma propriedade que o pacote não declara sensível, como `url`, continua recusado quando a variável falta ou está em branco, mas não é mascarado. As propriedades sensíveis, como os cabeçalhos de credencial, continuam como hoje.

**Critérios de aceite.**
1. Com `timeout: env("PROBE_TIMEOUT")` e `PROBE_TIMEOUT=2s`, um envio sem espera a um servidor que aceita a conexão e não responde devolve, com `on_error: "result"`, `kind=error`, `reason=transport` e `code=0` em menos de 3 s. O mesmo vale com o literal `timeout: 2s`.
2. Sem a propriedade, a mesma chamada continua levando 60 s.
3. Com `timeout: 2s` e `poll_timeout: 300s`, um `send` com espera a uma skill de `mhl serve a2a` que leva 70 s completa com `state=completed`. O prazo vale para cada requisição, e não para a espera.
4. `mhl lint` acusa uma propriedade que o pacote não declara, como `poll_timout: 5s`.
5. Com `url: env("PROBE_URL")`, sem padrão, a falha de uma chamada mostra a URL na mensagem, e um texto posterior com a URL sai inteiro. O token lido em `headers:` continua `[REDACTED]`.
6. Com `url: env("PROBE_URL")` e `PROBE_URL` ausente ou em branco, a chamada continua recusada antes de qualquer requisição.

Quando os critérios 1 a 3 forem atendidos e uma release do runtime listar o pacote, o `common/a2a.mh` pode ser trocado pelo `mhl.a2a`, fixado em `src/deployment/extensions.pin.json`, como o `mhl.data.sqlite`.
