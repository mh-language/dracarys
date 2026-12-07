# Comunicação A2A entre os agentes do Dracarys

A prova de conceito deve começar com o **Gendry** enviando ao **Three-Eyed Raven** uma candidata de correção validada e recebendo o número e a URL de um pull request simulado. Esse fluxo permite testar a identificação do remetente, a consulta do resultado e o reenvio da solicitação. O Three-Eyed Raven é o único agente autorizado a abrir pull requests. [Notificações na arquitetura](solucao.md#notificações-entre-agentes).

## Como o MHL expõe workflows por A2A

O comando `mhl serve a2a` expõe os workflows públicos de um diretório como *skills* A2A. O Agent Card em `/.well-known/agent-card.json` anuncia essas operações. O chamador envia `message/send` por HTTP com JSON-RPC, indica a skill em `params.message.metadata.skill` e passa os parâmetros em `params.message.metadata.input`. A resposta fornece um identificador de tarefa para consultar com `tasks/get`. Ao concluir a tarefa, o servidor devolve o resultado como texto JSON em `artifacts[0].parts[0].text`. [Servidores A2A no MHL](https://mh-language.github.io/mhl-core-runtime/Docs-Servers.dc.html#a2a).

O pacote oficial `mhl.a2a` pode substituir o cliente integrado em runtimes compatíveis e mantém a assinatura `send(message, context?)`. O README documenta os requisitos de compatibilidade e as opções de configuração do cliente. [Extensão oficial `mhl.a2a`](https://github.com/mh-language/mhl-core-runtime/blob/main/src/mhl-packages/mhl.a2a/README.md).

O servidor observado anuncia A2A `0.2` no Agent Card. Essa é a revisão do protocolo apresentada pelo servidor consultado. Para avaliar interoperabilidade com agentes externos, verificar no Agent Card a revisão anunciada pelo ambiente em teste e comparar o binding usado pelo cliente. A revisão 1.0 usa nomes JSON-RPC como `SendMessage` e `GetTask`. [A2A 0.2.6](https://a2a-protocol.org/v0.2.6/specification/), [especificação A2A 1.0](https://a2a-protocol.org/latest/specification/).

## Mensagens previstas

Os três agentes chamariam o Three-Eyed Raven. Toda solicitação inclui o monorepo e um identificador de notificação que o remetente reutiliza nas retentativas. A identidade do remetente deve vir da autenticação da conexão.

| Remetente | Dados enviados | Resultado esperado do monitor |
| --- | --- | --- |
| Drogon | Número da issue e identificador da execução que falhou. | Confirma o registro do vínculo entre issue e execução. |
| Gendry | Número da issue, branches de origem e destino, commit validado e evidências da validação. | Confere o commit publicado, abre ou recupera o PR e devolve seu número e URL. |
| Samwell Tarly | Identificador da automação, branches de origem e destino, commit verificado, descrição da migração e resultados das verificações. | Confere o commit publicado, abre ou recupera o PR de migração e devolve seu número e URL. |

### Exemplo do fluxo de correção

```mermaid
sequenceDiagram
    participant G as Gendry
    participant M as Three-Eyed Raven
    participant D as SQLite do monitor
    participant H as GitHub
    G->>G: Persiste a solicitação e o identificador da notificação
    G->>M: message/send com a candidata validada
    M-->>G: Identificador da tarefa A2A
    M->>D: Registra ou recupera a notificação
    M->>H: Confere o commit e consulta o PR da issue
    opt PR ainda pendente de abertura
        M->>H: Abre o PR para a candidata validada
    end
    M->>D: Persiste número e URL do PR
    G->>M: tasks/get
    M-->>G: Tarefa concluída com número e URL do PR
    G->>G: Registra a confirmação
    G->>H: Marca a issue como Em revisão
```

## Resultados da investigação e limites

| Verificação local | Resultado | Consequência para a prova de conceito |
| --- | --- | --- |
| Descoberta, envio e consulta | O Agent Card anunciou a skill. A chamada com metadados executou o workflow e `tasks/get` devolveu o resultado. | Exercitar o envio e a consulta em MHL com `http.post`, montando o envelope A2A com os campos tipados. |
| Cliente nativo `extension a2a.send()` | A chamada de texto falhou no workflow que exigia uma entrada tipada. A assinatura documentada recebe texto e um contexto opcional. | Usar JSON-RPC por `http.post` para passar explicitamente a skill e os dados. [Cliente A2A do MHL](https://mh-language.github.io/mhl-core-runtime/Docs-Reference.dc.html#a2a). |
| Reinício do servidor | Após o reinício, `tasks/get` devolveu tarefa desconhecida para o identificador anterior. | Persistir a entrega pendente no SQLite do remetente e o resultado no SQLite do monitor. Reenviar a solicitação com o mesmo identificador de notificação quando a tarefa A2A se perder. |
| Identidade do chamador | O workflow recebeu `context.principal` vazio mesmo com o token do servidor e o cabeçalho de principal configurados no teste. | Validar a autorização na entrada do serviço antes de usar credenciais reais do GitHub. A entrada privada da operação de PR deve aceitar apenas o Gendry autorizado para o monorepo. [Autenticação no MHL](https://mh-language.github.io/mhl-core-runtime/Docs-Servers.dc.html#server-auth). |

O identificador da tarefa A2A serve para acompanhar a tentativa de transporte. Para retomar a operação de negócio, o monitor usa a notificação persistida e a reserva compartilhada por issue. Se o GitHub tiver criado o PR e a resposta se perder, o monitor recupera o PR existente antes de confirmar a operação. O Gendry marca a issue como **Em revisão** após receber a confirmação com número e URL.

Uma tarefa `failed` ou `rejected` é uma recusa definitiva, e o remetente encerra a entrega. Uma falha passageira do monitor, como o banco ocupado (`SQLITE_BUSY`), não é recusa: a skill a captura e conclui a tarefa com `{status: "retry", reason}`. O remetente mantém a entrega pendente e a reenvia com o mesmo identificador de notificação, respeitando o backoff das entregas. A regra vale para todas as skills do monitor.

## Critérios para adotar A2A

1. Um workflow em MHL envia dados tipados, recebe o identificador da tarefa e consulta o resultado esperado em Docker local com GitHub simulado.
2. Após perda da confirmação, reinício do servidor ou reenvio simultâneo, a mesma solicitação devolve o mesmo número e URL. A contagem de PRs da candidata fica em um.
3. A entrada interna aceita a operação de PR apenas dos remetentes autorizados para aquele monorepo, o Gendry e o Samwell Tarly. Uma branch que passou a apontar para outro commit deve voltar para validação.
4. Com o fluxo de correção validado, aplicar o mesmo mecanismo de envio e confirmação às notificações de issue e ao pull request de migração.

## Solicitação aos mantenedores do MHL

**Situação.** Resolvida no MHL 3.1.0 (2026-12-06): `--principal-header` passa o cabeçalho para `context.principal`. O Dracarys continua com um servidor A2A por remetente, porque o token é compartilhado entre quem chama o mesmo servidor. Veja a [solicitação resolvida](solicitacoes-mhl/resolvidas/principal-no-a2a.md) e o [controle das solicitações](solicitacoes-mhl/README.md).

**Contexto.** O Dracarys usa a identidade do agente chamador para limitar quais operações o monitor pode executar. A verificação local usou o MHL 2.3.0.

**Comportamento observado.** Em um servidor A2A de loopback com token e cabeçalho de principal configurados, uma chamada legítima com entradas tipadas executou a skill, mas o resultado exibiu `context.principal` vazio. A confirmação da identidade fica a cargo da entrada interna até esse comportamento ser esclarecido.

**Pedido e aceite.** Confirmar o comportamento esperado de `--principal-header` no transporte A2A e, se necessário, propagar ao workflow a identidade fornecida pelo upstream autenticado. Uma chamada de teste autenticada deve disponibilizar em `context.principal` a mesma identidade configurada pelo upstream e permitir distingui-la de outra identidade autorizada.
