# Fixtures de teste do Dracarys

Use estas fixtures com um monorepo de teste, um banco SQLite vazio por cenário e uma aplicação-alvo simulada. Prepare cada cenário com o estado indicado, incluindo relógio, respostas do GitHub e respostas do fornecedor de IA. Os perfis, códigos de falha e o formato de issue abaixo são dados de teste até a definição dos contratos correspondentes. [Cenários de teste](cenarios-de-teste.md) · [Contrato OpenAPI](openapi.yaml).

## Automação de referência

A automação **Extrair pedidos** lê a tabela de pedidos da aplicação simulada. Recebe `reference_date` no formato `AAAA-MM-DD`, seleciona os registros dessa data, ordena por `order_id` e soma `amount_cents`. Um resultado bem-sucedido tem código de saída `0`. Cada execução começa com o conjunto de dados abaixo.

| `automation_id` | Variante | Perfil de teste |
| --- | --- | --- |
| `extract-orders` | Console. Lê a tabela HTML da aplicação simulada. | `linux-dotnet8-x64` ou `windows-dotnet8-x64`, conforme a instalação. |
| `extract-orders-winforms` | Windows Forms. Lê a mesma tabela em um `DataGridView` de teste. | `windows-dotnet-framework-48-x86`, com Drogon na sessão gráfica dedicada. |
| `extract-orders-audit` | Segunda automação Console cadastrada, com os mesmos dados. | Mesmo perfil Console da instalação. Desabilitada na instância usada nos testes de filtro. |

```yaml
orders:
  - order_id: P-1002
    date: '2026-12-03'
    amount_cents: 7500
  - order_id: P-1003
    date: '2026-12-02'
    amount_cents: 4000
  - order_id: P-1001
    date: '2026-12-03'
    amount_cents: 12500
```

Para `reference_date: '2026-12-03'`, o campo `result.data` da API deve conter os valores abaixo.

```json
{
  "order_ids": ["P-1001", "P-1002"],
  "total_orders": 2,
  "total_amount_cents": 20000
}
```

Para `2026-12-02`, o resultado esperado é apenas `P-1003`, com `total_orders: 1` e `total_amount_cents: 4000`. Use as duas datas nas execuções simultâneas para conferir se os resultados foram associados aos comandos corretos.

## Comportamentos da aplicação simulada

Configure o comportamento fora dos parâmetros da automação. Assim, a mesma solicitação e a mesma versão de código podem produzir resultados distintos quando a aplicação muda.

| Fixture | Resposta da aplicação | Resultado esperado |
| --- | --- | --- |
| `original-layout` | HTTP `200` com tabela HTML `id="orders"`. No Windows Forms, o controle tem `Name="orders"`. | As versões A e B extraem os pedidos e devolvem o resultado esperado para a data solicitada. |
| `changed-layout` | HTTP `200` com a mesma tabela e os mesmos dados, com `id="orders-v2"`. No Windows Forms, altere o `Name` para `orders-v2`. | A versão A falha com `ELEMENT_NOT_FOUND` e saída `2`. A versão B extrai os pedidos. A política de teste abre issue quando A roda em uma execução normal. |
| `unavailable` | A aplicação Console responde HTTP `503` em todas as tentativas. | A política de teste classifica a falha como transitória, registra `APPLICATION_UNAVAILABLE` e produz zero issues de correção. |
| `controlled-slow` | A aplicação informa ao teste que recebeu a primeira solicitação e aguarda a liberação de uma barreira antes de devolver `original-layout`. | O teste pode manter uma execução em andamento para sincronizar B ou enfileirar outra execução. Após liberar a barreira, a primeira execução termina com a versão que a iniciou. |
| `persistent-timeout` | A aplicação segura a resposta por mais tempo que o timeout configurado em todas as tentativas. | O Drogon registra duas tentativas com `TIMEOUT` e o estado terminal `failed`, de acordo com a política de teste abaixo. |

## Versões do monorepo e configuração

Use a branch `main` do monorepo de teste. **A** representa o commit inicial, que encontra somente o seletor `orders`. **B** representa o commit com a correção candidata, que encontra `orders` e `orders-v2`. Registre os SHAs reais gerados pela fixture e use-os ao preencher `executed_version`. Em dublês sem Git, use `A` e `B` como identificadores de versão.

```yaml
instance:
  enabled_automations: [extract-orders]
  max_concurrent_executions: 1
  max_attempts: 2
  attempt_timeout_seconds: 2
monitor:
  branch: main
  max_attempts: 2
fixer:
  base_branch: main
  max_concurrent_fixes: 1
  max_attempts: 2
test_policy:
  execution:
    retry: [TIMEOUT, APPLICATION_UNAVAILABLE]
    open_issue: [ELEMENT_NOT_FOUND]
  monitor:
    retry: [GIT_TRANSIENT]
  ai_provider:
    retry_http: [503]
```

Os nomes acima são chaves da fixture. Mapeie-os para as variáveis de ambiente da implementação quando os nomes definitivos estiverem disponíveis. As chaves `clock` (`before_trigger`, `trigger`, `time_zone`), `instance.scheduler_enabled` e `instance.schedule` saíram em 2026-12-06 com os cenários EX-03 e EX-04, porque o Dracarys não agenda execuções. Conte a tentativa inicial no limite. Para a barreira de concorrência e sincronização, aumente o timeout da fixture para `30` segundos e libere a resposta assim que a condição testada for observada.

### Respostas simuladas do Git

| Fixture | Estado inicial e sequência de respostas | Estado esperado |
| --- | --- | --- |
| `clone-success` | Cópia local ausente, remoto em A, clone bem-sucedido. | Versão disponível A. |
| `remote-unchanged` | Local A, remoto A, `fetch` bem-sucedido. | Versão disponível A. |
| `remote-updated` | Local A, remoto B, `fetch` e `pull` bem-sucedidos. | Versão disponível B para novas execuções. |
| `fetch-failure` | Local A, remoto B, `fetch` retorna `GIT_TRANSIENT` nas duas tentativas. | Versão disponível A e erro registrado. |
| `pull-failure` | Local A, remoto B, `fetch` localiza B e `pull` retorna `GIT_TRANSIENT` nas duas tentativas. | Versão disponível A e erro registrado. |
| `clone-failure` | Cópia local ausente e clone retorna `GIT_TRANSIENT` nas duas tentativas. | Monorepo indisponível para execução. |
| `git-transient` | Local A, remoto B. O primeiro `fetch` falha com `GIT_TRANSIENT`. A segunda tentativa conclui `fetch` e `pull`. | Versão disponível B após duas tentativas. |

## Exemplos de issues

### Issue #42 válida

**Título** `Extract orders fails after the table selector changed`

Para este exemplo de modelo, a issue tem uma seção `Failure data` com um bloco YAML. Use `automation_id`, `execution_id`, `executed_version` e `failure_code` como campos obrigatórios para o parser de teste. O título e o texto ajudam na triagem. Em um teste com repositório Git real, substitua `A` pelo SHA registrado para a versão A.

````markdown
## Failure data

```yaml
automation_id: extract-orders
execution_id: cd1d4754-e57a-4162-8f4a-d9ab2df7f107
executed_version: A
failure_code: ELEMENT_NOT_FOUND
```

## How to reproduce

Run `extract-orders` with `reference_date` set to `2026-12-03` and select `changed-layout` in the test application.

## Observed result

Version A looks for `orders`. The application returns `orders-v2` and the automation exits with code 2.

## Expected result

The automation extracts P-1001 and P-1002 in order, with a total amount of 20000 cents. The original layout is still accepted.
````

### Variações de entrada e estado no GitHub

Use o corpo da issue #42 como base para as seguintes variações. Substitua o `execution_id` por um UUID distinto ao carregar mais de uma issue no mesmo teste.

| Issue | Dados e estado inicial | Verificação esperada |
| --- | --- | --- |
| `#42` | Corpo padrão, aberta, sem reserva e sem pull request. | Uma instância do Gendry reserva a issue, marca **Em andamento** e segue para a correção. Quando duas instâncias tentam reservar a issue, só uma obtém a reserva. |
| `#43` | `automation_id: extract-orders-audit`, aberta, sem reserva. | A instância que atende apenas `extract-orders` deixa a issue disponível para outra instância. |
| `#44` | Campo `automation_id` ausente no bloco YAML. | O parser sinaliza que o identificador não foi fornecido. |
| `#45` | `automation_id: unknown-automation`, aberta. | O Gendry identifica que a automação não está cadastrada antes de editar código. |
| `#46` | Corpo válido, estado **Em revisão**, pull request aberto `#101` vinculado. | O pull request `#101` é o único vinculado após um novo ciclo do Gendry. |
| `#47` | Corpo válido, estado **Em andamento**, reserva da instância `fixer-a`. | `fixer-b` não obtém a reserva enquanto ela estiver válida. Simule a recuperação por um evento de teste depois de definir a política. |

Para as issues `#44` e `#45`, o resultado comum é interromper a preparação da correção antes da edição. A resposta ao autor e a mudança de estado dependem da regra definitiva.

## Correção candidata e dublês de IA

Use este arquivo mínimo na versão A do monorepo de teste, em `automations/extract-orders/Selectors.cs`. A automação de referência usa `IsOrdersGrid` para escolher a tabela ou o controle.

```csharp
internal static class Selectors
{
    internal static bool IsOrdersGrid(string id) => id == "orders";
}
```

Esta alteração é o resultado esperado do CLI simulado e o patch devolvido pela API simulada. Ela também pode ser aplicada para preparar o commit B da fixture.

```diff
diff --git a/automations/extract-orders/Selectors.cs b/automations/extract-orders/Selectors.cs
--- a/automations/extract-orders/Selectors.cs
+++ b/automations/extract-orders/Selectors.cs
@@ -1,4 +1,4 @@
 internal static class Selectors
 {
-    internal static bool IsOrdersGrid(string id) => id == "orders";
+    internal static bool IsOrdersGrid(string id) => id == "orders" || id == "orders-v2";
 }
```

| Fixture | Entrada e resposta do dublê | Verificação esperada |
| --- | --- | --- |
| `cli-success` | Recebe o diretório da branch de trabalho da issue #42, aplica o patch nesse diretório e sai com código `0`. | A alteração está na branch reservada. A versão candidata passa com `original-layout` e `changed-layout`. |
| `api-success` | Devolve HTTP `200`. O dublê do adaptador entrega `summary: Accept both selectors` e o patch acima. | O Gendry aplica e valida o mesmo diff. A resposta simulada representa a saída do adaptador do Dracarys. |
| `provider-invalid-key` | Responde HTTP `401` na primeira chamada. | Falha de autenticação registrada, uma tentativa e zero pull requests na política de teste. |
| `provider-unavailable` | Responde HTTP `503` nas duas chamadas. | Duas tentativas registradas e zero pull requests. O tratamento da reserva segue a política de recuperação configurada no teste. |

No fluxo bem-sucedido da issue #42, use `fix/42-extract-orders` como branch de teste e `#100` como número devolvido pelo dublê do GitHub ao Three-Eyed Raven. Verifique o vínculo com `#42`, o diff de `Selectors.cs`, os resultados da validação dos dois layouts e a transição **Em andamento** → **Em revisão** quando o Gendry recebe a confirmação do monitor.

Para testar o reenvio, descarte a primeira confirmação e devolva o pull request `#100` quando o monitor consultar o GitHub. Para testar a validação do commit, faça a branch apontar para um commit diferente daquele informado na solicitação.

## Exemplos HTTP para integração

### Solicitar execução sob demanda

Use este corpo para `POST /v1/executions` com `Idempotency-Key: fixture-ex01-01`.

```json
{
  "automation_id": "extract-orders",
  "parameters": {
    "reference_date": "2026-12-03"
  }
}
```

O dublê devolve `202` com `Location: /v1/executions/4ed42947-38a3-4bd1-9682-d87f82a1888d`.

```json
{
  "id": "4ed42947-38a3-4bd1-9682-d87f82a1888d"
}
```

Repita a solicitação com a mesma chave e o mesmo corpo dentro da janela de teste. A resposta deve conservar o identificador e a fila deve conter um comando. Com a mesma chave e `reference_date` igual a `2026-12-02`, espere `409` e `code: IDEMPOTENCY_CONFLICT`.

### Consultar uma execução que gerou a issue #42

Após abrir a issue, `GET /v1/executions/cd1d4754-e57a-4162-8f4a-d9ab2df7f107` devolve HTTP `200` com este resultado.

```json
{
  "id": "cd1d4754-e57a-4162-8f4a-d9ab2df7f107",
  "automation_id": "extract-orders",
  "origin": "manual",
  "status": "failed",
  "created_at": "2026-12-03T13:00:00Z",
  "started_at": "2026-12-03T13:00:01Z",
  "finished_at": "2026-12-03T13:00:02Z",
  "attempts": 1,
  "executed_version": "A",
  "result": {
    "summary": "The orders table was not found.",
    "exit_code": 2,
    "failure": {
      "code": "ELEMENT_NOT_FOUND",
      "message": "The orders selector does not exist in the current layout."
    },
    "issue_url": "https://github.example.test/fixtures/automations/issues/42"
  }
}
```

### Solicitar validação da versão candidata

Corpo enviado pelo Gendry a `POST /v1/internal/validations` sem credenciais de autenticação. Cadastre `candidate-42-01` como referência imutável ao conteúdo da versão B antes da solicitação.

```json
{
  "automation_id": "extract-orders",
  "issue_number": 42,
  "candidate_version_id": "candidate-42-01",
  "profile_id": "linux-dotnet8-x64",
  "parameters": {
    "reference_date": "2026-12-03"
  }
}
```

Espere `202` com um novo identificador. Ao consultar o resultado, verifique `origin: validation`, `executed_version: candidate-42-01`, `status: succeeded` e o resultado de dois pedidos sob `changed-layout`. Para Windows nativo, use `windows-dotnet8-x64` ao repetir a validação Console.

## Migração de automações legadas

Use cópias da automação de referência com commit de origem fixo em uma branch de teste. Configure o horário e o fuso do monorepo para o teste diário, `SAMWELL_TARGET_DOTNET` com o .NET de destino e `SAMWELL_TARGET_PROFILE` com um perfil Linux do índice compatível com o host. A IA é simulada, com o patch de migração de cada fixture. A seleção só lê os projetos, então as automações que servem apenas à seleção não precisam compilar. No MI-02, a versão migrada, executada pela API depois do merge, deve devolver a soma, os identificadores dos pedidos e o código de saída conhecidos da versão legada.

| Fixture | Preparação |
| --- | --- |
| `winforms-convertible` | Use uma versão Windows Forms em .NET Framework cuja tela só recebe a data de referência e exibe o resultado. O patch de migração a converte em Console, com a data por argumento e os mesmos dados no resultado. |
| `winforms-interactive` | Use uma variante em que o operador precisa selecionar pedidos diretamente na grade, sem entrada equivalente em modo Console. A resposta simulada da IA declara a conversão inviável e aponta a seleção na grade. |
| `incompatible-dependency` | Configure uma biblioteca referenciada indiretamente que exija uma API exclusiva do .NET Framework, sem alternativa configurada. |
| `windows-only-api` | Use uma candidata Console que compila no .NET de destino, mas lê o registro do Windows com `Microsoft.Win32.Registry`, o que o analisador CA1416 aponta. |
| `interrupted-publication` | Faça o push da branch de migração da candidata aprovada no repositório de teste, interrompa o agente antes de solicitar o pull request e retome o mesmo ciclo. |
| `two-eligible` | Cadastre duas automações .NET Framework distintas no mesmo monorepo. Na variante de bloqueio, use `incompatible-dependency` na automação selecionada. |
| `migration-history` | Registre uma tentativa bloqueada com `incompatible-dependency`. Substitua a dependência em um novo commit, avance o relógio para outro dia, migre a automação até o pull request e reinicie o agente com o mesmo arquivo SQLite. |
| `legacy-versions` | Cadastre quatro automações elegíveis cujos projetos usam `TargetFrameworkVersion` `v3.5` (formato antigo), `netcoreapp2.1`, `net6.0` e o .NET de destino. |
| `human-decision` | Cadastre duas automações elegíveis: uma com pull request de migração aberto e outra com pull request de migração fechado sem merge no commit de origem atual. Depois, crie um novo commit na pasta da segunda. |

## Combinação das fixtures por cenário

| Cenários | Combinação principal |
| --- | --- |
| EX-01, EX-02 | A com `original-layout`. Use a variante gráfica no EX-02. EX-03 e EX-04 foram removidos em 2026-12-06. |
| EX-05, EX-06 | Use o par `extract-orders` e `extract-orders-audit` para o filtro. Para incompatibilidade, use uma instância de teste em que o runtime exigido pelo perfil esteja indisponível. |
| EX-07, EX-08, EX-09, EX-10 | Respectivamente `controlled-slow` com duas datas, `persistent-timeout`, A com `changed-layout` e `unavailable`. |
| MO-01, MO-02, MO-03 | Respectivamente `clone-success`, `remote-unchanged` e `remote-updated` com uma execução A retida pela barreira de `controlled-slow`. |
| MO-04, MO-05, MO-06 | Respectivamente `fetch-failure` e `pull-failure`, `clone-failure` e `git-transient`. |
| MO-07, MO-08 | Use a solicitação da issue #42 com perda da confirmação do PR #100 ou com mudança do commit da branch, respectivamente. |
| CO-01, CO-02, CO-03, CO-04, CO-05 | Issue #42 com uma ou duas instâncias do Gendry, seguida dos casos #46, #43 e #44/#45. |
| CO-06, CO-07, CO-08, CO-09, CO-10 | Validação de `candidate-42-01`, `cli-success`, `api-success`, as duas falhas de fornecedor e a reserva da issue #47. |
| MI-01 | Use `two-eligible`, controle o relógio com duas instâncias e reinicie a instância que obteve a reserva. |
| MI-02, MI-03 | Use `winforms-convertible` e `winforms-interactive`, respectivamente. No MI-02, faça o merge do pull request no repositório de teste e execute a automação pela API depois da sincronização. |
| MI-04, MI-05, MI-06 | Respectivamente `two-eligible` com a selecionada bloqueada, `interrupted-publication` e `windows-only-api`. |
| MI-07 | Use `migration-history` e confira os dois registros após o reinício. |
| MI-08, MI-09 | Use `legacy-versions` e `human-decision`, respectivamente. |
| IN-01, IN-02, IN-03, IN-04, IN-05 | Fluxo A com `changed-layout` até PR #100. Em seguida, integre B à `main` do repositório de teste e execute novamente. Para homologação, use `original-layout` com os perfis de cada ambiente. Remova a URL do monorepo ou informe `abc` como timeout no teste de configuração. Para o reinício, use Windows Forms e a agenda da fixture. |
| IN-06 | Use uma credencial por agente e confira a permissão de abertura de pull requests no monorepo de teste. |
| IN-07, IN-08 | Prepare uma automação Console com um perfil .NET 10 e informe uma versão correspondente do SDK no build. Na segunda montagem, omita `DRACARYS_DOTNET_SDK_VERSION`. |
