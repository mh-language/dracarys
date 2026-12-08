# Roteiro nível 1: uma execução pela API e uma falha que vira issue

> **Ambiente de teste, não a instalação final.** Este roteiro sobe o compose dos testes E2E, com os dublês (FakeGitHub, FakeTargetApp) e as variáveis do arnês (`FAKE_*`, `E2E_*`), que não existem na versão final. A instalação e a operação reais vêm com a Fase 10 (compose de produção, modelos `.env`, `verify.mh` e `INSTALL.md`), e o teste com o GitHub e a IA reais fica para o fim, na ordem do plano (decisão do usuário de 2026-12-07).

Neste roteiro você mesmo dispara o Dracarys e acompanha cada etapa. Ao final, terá visto:

```
você (curl) → API → Drogon executa extract-orders → sucesso
você muda o layout da aplicação → Drogon executa → falha ELEMENT_NOT_FOUND
  → Drogon abre a issue #42 no GitHub → avisa o Three-Eyed Raven (A2A) → Raven registra
```

O Gendry, que corrige a issue, fica para o nível 2.

Tudo roda em contêineres na sua máquina:
- **Programas reais:** API, Drogon, Raven, git, SQLite e a automação .NET 8 `extract-orders`.
- **Dublês:**
  - o GitHub é o **FakeGitHub**;
  - a aplicação de onde a automação extrai os pedidos é a **FakeTargetApp**.
- **Credenciais:** nenhuma real entra aqui.

Todos os comandos e saídas abaixo foram conferidos em 2026-12-07. As saídas mostradas são as daquela rodada: os ids e os horários mudam a cada vez.

## 0. Antes de começar

- O Docker Desktop precisa estar rodando. Você também precisa do `curl` e do `jq` (`brew install jq`).
- Rode tudo a partir da raiz do repositório: `cd ~/dev/dracarys`.
- O roteiro usa um stack separado do stack dos testes E2E. Ele tem outro nome de projeto (`dracarys-demo`), outras portas (19000 a 19711) e outro diretório de repositórios. Por isso, ele não apaga nem altera nada dos testes.
- **Evite rodar o roteiro enquanto uma suíte E2E (`mhl test src/tests/e2e/...`) estiver rodando.** As imagens são `linux/amd64`, emuladas no Mac, e as tentativas do Drogon nos testes têm limite de 2 s. Com os dois stacks ao mesmo tempo, os testes podem falhar por lentidão.

## 1. Preparar o terminal

Cole este bloco no terminal em que vai trabalhar. Se abrir outro terminal, cole de novo nele.

```sh
cd ~/dev/dracarys
export COMPOSE_PROJECT_NAME=dracarys-demo
export E2E_GATEWAY_PORT=19000 FAKE_GITHUB_PORT=19080 FAKE_TARGET_APP_PORT=19081
export FAKE_AI_PROVIDER_PORT=19082 RAVEN_A2A_DROGON_PORT=19710 RAVEN_A2A_GENDRY_PORT=19711
export FAKE_GITHUB_REPOS_DIR="$HOME/.cache/dracarys/demo-repos"
dc() { docker compose -f src/tests/e2e/compose.test.yml "$@"; }
API=http://127.0.0.1:19000
GITHUB=http://127.0.0.1:19080
APP=http://127.0.0.1:19081
```

Em todos os passos, `dc` é o `docker compose` deste stack.

## 2. Subir o stack

```sh
mkdir -p "$FAKE_GITHUB_REPOS_DIR"
dc up -d --build
dc ps
```

- **Tempo:** a primeira vez pode levar vários minutos, porque constrói as imagens emuladas. Com as imagens prontas, leva segundos.
- **O que você deve ver no `dc ps`:** `nginx`, `api`, `drogon`, `raven-sync`, `raven-a2a-drogon`, `raven-a2a-gendry`, `fake-github`, `fake-target-app` e `fake-ai-provider` no estado `Up`.

| Serviço | Papel |
|---|---|
| `nginx` → `api` | A API HTTP do Dracarys, em `localhost:19000`. Grava o pedido no banco do Drogon. |
| `drogon` | O loop que pega os pedidos, executa a automação e abre a issue quando a falha é corrigível. |
| `raven-sync` | Mantém a cópia do monorepo em dia e diz ao Drogon qual versão está disponível. |
| `raven-a2a-drogon` | O servidor A2A em que o Drogon avisa o Raven de cada issue aberta. |
| `fake-github` | O GitHub de mentira: o monorepo por git e a API REST das issues, em `localhost:19080`. |
| `fake-target-app` | A aplicação de onde `extract-orders` lê os pedidos, em `localhost:19081`. O `/_control` dela muda o layout e o modo. |
| `raven-a2a-gendry`, `fake-ai-provider` | Do Gendry. Ficam parados neste nível. |

Os serviços `validate-*`, `prepare-monorepo` e `prepare-candidates` rodam uma vez na subida e terminam. É normal que apareçam como `Exited (0)` em `dc ps -a`.

## 3. Conferir que o stack está pronto

```sh
dc logs --no-log-prefix raven-sync | grep -v '^step: ' | head -4
dc logs --no-log-prefix drogon | grep -v '^step: '
```

O que você deve ver (o commit é o do monorepo de teste):

```text
[INFO] raven sync started; interrupted runs closed: 0
[INFO] sync run 1: succeeded after 1 attempt(s) (clone); available: bab8e48523f85414ce79609fae57cc2838ff8e23
[INFO] sync run 2: succeeded after 1 attempt(s) (fetch); available: bab8e48523f85414ce79609fae57cc2838ff8e23
...
[INFO] drogon started; deliveries held by HTTP 401 released: 0
[INFO] catalog loaded from bab8e48523f85414ce79609fae57cc2838ff8e23: 3 automation(s), 5 profile(s); enabled: extract-orders
```

O Raven clonou o monorepo do FakeGitHub e publicou a versão disponível. O Drogon leu o catálogo dessa versão: são 3 automações, e só a `extract-orders` está habilitada nesta instância. Se a linha `catalog loaded` ainda não apareceu, espere alguns segundos e repita.

**Dica:** abra um segundo terminal, cole o bloco do passo 1 e deixe o log do Drogon correndo enquanto faz os próximos passos. O `grep` esconde as linhas `step:`, que o runtime escreve a cada volta do loop.

```sh
dc logs -f --no-log-prefix drogon | grep --line-buffered -v '^step: '
```

## 4. Uma execução que dá certo

```sh
curl -s -i -X POST $API/v1/executions \
  -H 'Content-Type: application/json' \
  -H 'Idempotency-Key: demo-ok-1' \
  -d '{"automation_id":"extract-orders","parameters":{"reference_date":"2026-12-03"}}'
```

A API responde **202** na hora, com o `id` do pedido e o `Location` onde ler o resultado:

```text
HTTP/1.1 202 Accepted
Location: /v1/executions/01a251d4-647a-7def-9a9e-f4a404e9795e

{"id":"01a251d4-647a-7def-9a9e-f4a404e9795e"}
```

Guarde o id e consulte o estado. Repita o `curl` até o `status` sair de `pending` ou `running`, o que leva uns 15 s:

```sh
OK=01a251d4-647a-7def-9a9e-f4a404e9795e   # use o id que voltou para você
curl -s $API/v1/executions/$OK | jq .
```

```json
{
  "id": "01a251d4-647a-7def-9a9e-f4a404e9795e",
  "automation_id": "extract-orders",
  "origin": "manual",
  "status": "succeeded",
  "attempts": 1,
  "executed_version": "bab8e48523f85414ce79609fae57cc2838ff8e23",
  "result": {
    "summary": "Extracted 2 orders for 2026-12-03.",
    "exit_code": 0,
    "data": { "order_ids": ["P-1001", "P-1002"], "total_amount_cents": 20000, "total_orders": 2 }
  }
}
```

O caminho até aqui:
1. A API gravou o pedido.
2. O Drogon o reservou, fixou a versão `executed_version`, compilou a automação dessa versão e a executou contra a FakeTargetApp.
3. A automação extraiu 2 pedidos.

O log do loop do Drogon mostra só a partida. Cada execução escreve as próprias linhas num arquivo:

```sh
dc exec -T drogon cat /var/lib/dracarys/logs/worker/$OK.log | grep -v -e '^step: ' -e '^session: '
```

```text
[INFO] attempt 1: exit 0; stdout: Extracted 2 orders for 2026-12-03.; stderr:
[INFO] command 01a251d4-...: succeeded after 1 attempt(s) on bab8e48523f85414ce79609fae57cc2838ff8e23
```

**Idempotência.** Repita o mesmo `POST`, com a mesma `Idempotency-Key`. Volta o mesmo `id`, e nenhuma execução nova é criada.

## 5. Uma falha que vira issue

Mude o layout da FakeTargetApp. A tabela de pedidos "some", como se a aplicação real tivesse mudado a tela:

```sh
curl -s -X POST $APP/_control/layout -H 'Content-Type: application/json' -d '{"layout":"changed"}'
```

Peça outra execução, com uma chave nova:

```sh
FALHA=$(curl -s -X POST $API/v1/executions \
  -H 'Content-Type: application/json' -H 'Idempotency-Key: demo-falha-1' \
  -d '{"automation_id":"extract-orders","parameters":{"reference_date":"2026-12-03"}}' | jq -r .id)
echo $FALHA
```

Depois de uns 10 s, consulte:

```sh
curl -s $API/v1/executions/$FALHA | jq '{status, attempts, result}'
```

```json
{
  "status": "failed",
  "attempts": 1,
  "result": {
    "summary": "The orders table was not found.",
    "exit_code": 2,
    "failure": {
      "code": "ELEMENT_NOT_FOUND",
      "message": "The orders selector does not exist in the current layout."
    },
    "issue_url": "https://github.example.test/e2e/monorepo/issues/42"
  }
}
```

- **Por que não houve nova tentativa:** a política do teste classifica `ELEMENT_NOT_FOUND` como corrigível. Repetir não adianta, então o Drogon abriu uma issue.
- **Por que #42:** o FakeGitHub numera a primeira issue como #42, como nas fixtures.
- **Endereço:** o host `github.example.test` é só o endereço "público" do dublê e não abre no navegador. A issue se lê pela API dele, no passo seguinte.

## 6. A issue no GitHub

```sh
curl -s $GITHUB/repos/e2e/monorepo/issues/42 -H 'Authorization: Bearer token-drogon' \
  | jq '{number, title, state, labels: [.labels[].name], user: .user.login}'
curl -s $GITHUB/repos/e2e/monorepo/issues/42 -H 'Authorization: Bearer token-drogon' | jq -r .body
```

```json
{ "number": 42, "title": "extract-orders fails with ELEMENT_NOT_FOUND", "state": "open",
  "labels": ["dracarys:fix"], "user": "drogon" }
```

O corpo tem quatro seções, e o Gendry lê a primeira:
- **Failure data:** o bloco yaml com `automation_id`, `execution_id`, `executed_version` e `failure_code`.
- **How to reproduce:** a versão e os parâmetros da execução.
- **Observed result:** o resultado e a saída da última tentativa.
- **Expected result:** a última execução bem-sucedida, a do passo 4.

## 7. O aviso ao Raven

No log do Drogon, depois da falha:

```text
[INFO] command 01a251d4-...: ELEMENT_NOT_FOUND classified as fixable
[INFO] command 01a251d4-...: issue #42 opened: https://github.example.test/e2e/monorepo/issues/42
[INFO] command 01a251d4-...: RegisterIssue for issue #42 recorded as delivery 01a251d4-dc96-...
[INFO] delivery 01a251d4-dc96-... (RegisterIssue): pending -> sent: submitted
[INFO] delivery 01a251d4-dc96-... (RegisterIssue): sent -> terminal: {"status":"registered"}
```

O Drogon gravou a entrega antes de enviá-la. Assim, se o Raven estivesse fora do ar, ele reenviaria a mesma entrega depois. O Raven respondeu `registered`.

O servidor A2A do Raven não escreve log nesta versão do MHL (solicitação 10). Para ver o lado dele, leia o banco do Raven com o programa auxiliar que os testes usam:

```sh
dc exec -T raven-a2a-drogon mhl run /opt/dracarys/agents/tests/fixtures/raven-notifications.mh \
  --env-file /dev/null --state-dir /tmp/raven-notifications 2>&1 | grep -o '{.*' | head -1 | jq .
```

O que você deve ver:
- Em `links`, a issue 42 ligada ao `execution_id` da falha.
- Em `notifications`, o `RegisterIssue` recebido do `drogon`, com `status: registered`.

O mesmo vale para o banco do Drogon. Este comando só lê:

```sh
dc exec -T drogon mhl run /opt/dracarys/agents/tests/fixtures/drogon-commands.mh \
  --env-file /dev/null --state-dir /tmp/drogon-commands --input ids=$FALHA 2>&1 \
  | grep -o 'drogon: {.*' | sed 's/^drogon: //' \
  | jq '{catalog, commands: [.commands[] | {id, status, failure_class, issue_number}], deliveries: [.deliveries[] | {operation, status, response}]}'
```

O comando aparece com `failure_class: fixable` e `issue_number: 42`, e a entrega aparece `terminal`, com `{"status": "registered"}`.

## 8. Extra: uma falha que não vira issue

Volte o layout ao normal e deixe a aplicação "fora do ar":

```sh
curl -s -X POST $APP/_control/reset
curl -s -X POST $APP/_control/mode -H 'Content-Type: application/json' -d '{"mode":"unavailable"}'
FORA=$(curl -s -X POST $API/v1/executions \
  -H 'Content-Type: application/json' -H 'Idempotency-Key: demo-indisponivel-1' \
  -d '{"automation_id":"extract-orders","parameters":{"reference_date":"2026-12-03"}}' | jq -r .id)
```

Depois de uns 10 s:

```sh
curl -s $API/v1/executions/$FORA | jq '{status, attempts, failure: .result.failure.code}'
curl -s "$GITHUB/repos/e2e/monorepo/issues?state=all" -H 'Authorization: Bearer token-drogon' | jq '[.[].number]'
curl -s -X POST $APP/_control/reset
```

O resultado esperado:
- O `status` é `failed`, com **2 tentativas** e o código `APPLICATION_UNAVAILABLE`.
- A lista de issues continua só `[42]`.

A falha é transitória: o Drogon tentou de novo até o máximo da política, que é 2, e não abriu issue, porque uma correção de código não resolveria.

## 9. Desligar

```sh
dc down -v
rm -rf "$FAKE_GITHUB_REPOS_DIR"
```

O `down -v` apaga os contêineres, a rede e os volumes do `dracarys-demo`, com os bancos e as cópias. Na próxima subida, tudo começa do zero e a primeira issue volta a ser a #42.

## Se algo der errado

- **Porta ocupada no `up`:** troque as portas no bloco do passo 1 e cole de novo. Ajuste também `API`, `GITHUB` e `APP`.
- **`catalog loaded` não aparece:** veja `dc logs validate-drogon validate-raven prepare-monorepo raven-sync`. Um `validate-*` que saiu com erro cita a variável com problema.
- **A execução fica em `pending`:** o Drogon só executa depois de carregar o catálogo (passo 3). Veja o log dele.
- **Sobrou algo de uma rodada anterior:** `dc down -v` com o bloco do passo 1 colado limpa o `dracarys-demo`, e só ele.

## O que este nível mostra e o que fica de fora

- **Mostra:** o caminho real entre os componentes do Dracarys:
  - a API grava o pedido;
  - o Drogon reserva, materializa a versão, compila, executa, classifica a falha e abre a issue;
  - o aviso ao Raven por A2A, com reenvio garantido;
  - o registro no banco do Raven.

  Tudo com processos, git e SQLite de verdade.
- **Fica de fora:**
  - **O Gendry** corrigindo a issue e o Raven abrindo o PR: é o nível 2, depois da F08-T09.
  - **O GitHub real e uma IA real:** é o nível 3, que pede um repositório de teste e credenciais suas.
