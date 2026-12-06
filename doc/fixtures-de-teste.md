# Fixtures de teste do Dracarys

Use estas fixtures com um monorepo de teste, um banco SQLite vazio por cenário e uma aplicação-alvo simulada. Prepare cada cenário com o estado indicado, incluindo relógio, respostas do GitHub e respostas do fornecedor de IA. Os perfis, códigos de falha e o formato de issue abaixo são dados de teste até a definição dos contratos correspondentes. [Cenários de teste](cenarios-de-teste.md) · [Contrato OpenAPI](openapi.yaml).

## Automação de referência

A automação **Extrair pedidos** lê a tabela de pedidos da aplicação simulada. Recebe `data_referencia` no formato `AAAA-MM-DD`, seleciona os registros dessa data, ordena por `pedido_id` e soma `valor_centavos`. Um resultado bem-sucedido tem código de saída `0`. Cada execução começa com o conjunto de dados abaixo.

| `automacao_id` | Variante | Perfil de teste |
| --- | --- | --- |
| `extrair-pedidos` | Console. Lê a tabela HTML da aplicação simulada. | `linux-dotnet8-x64` ou `windows-dotnet8-x64`, conforme a instalação. |
| `extrair-pedidos-winforms` | Windows Forms. Lê a mesma tabela em um `DataGridView` de teste. | `windows-dotnet-framework-48-x86`, com Drogon na sessão gráfica dedicada. |
| `extrair-pedidos-auditoria` | Segunda automação Console cadastrada, com os mesmos dados. | Mesmo perfil Console da instalação. Desabilitada na instância usada nos testes de filtro. |

```yaml
pedidos:
  - pedido_id: P-1002
    data: '2026-12-03'
    valor_centavos: 7500
  - pedido_id: P-1003
    data: '2026-12-02'
    valor_centavos: 4000
  - pedido_id: P-1001
    data: '2026-12-03'
    valor_centavos: 12500
```

Para `data_referencia: '2026-12-03'`, o campo `resultado.dados` da API deve conter os valores abaixo.

```json
{
  "pedido_ids": ["P-1001", "P-1002"],
  "total_pedidos": 2,
  "valor_total_centavos": 20000
}
```

Para `2026-12-02`, o resultado esperado é apenas `P-1003`, com `total_pedidos: 1` e `valor_total_centavos: 4000`. Use as duas datas nas execuções simultâneas para conferir se os resultados foram associados aos comandos corretos.

## Comportamentos da aplicação simulada

Configure o comportamento fora dos parâmetros da automação. Assim, a mesma solicitação e a mesma versão de código podem produzir resultados distintos quando a aplicação muda.

| Fixture | Resposta da aplicação | Resultado esperado |
| --- | --- | --- |
| `layout-original` | HTTP `200` com tabela HTML `id="pedidos"`. No Windows Forms, o controle tem `Name="pedidos"`. | As versões A e B extraem os pedidos e devolvem o resultado esperado para a data solicitada. |
| `layout-alterado` | HTTP `200` com a mesma tabela e os mesmos dados, com `id="pedidos-v2"`. No Windows Forms, altere o `Name` para `pedidos-v2`. | A versão A falha com `ELEMENTO_AUSENTE` e saída `2`. A versão B extrai os pedidos. A política de teste abre issue quando A roda em uma execução normal. |
| `indisponivel` | A aplicação Console responde HTTP `503` em todas as tentativas. | A política de teste classifica a falha como transitória, registra `APLICACAO_INDISPONIVEL` e produz zero issues de correção. |
| `lenta-controlada` | A aplicação informa ao teste que recebeu a primeira solicitação e aguarda a liberação de uma barreira antes de devolver `layout-original`. | O teste pode manter uma execução em andamento para sincronizar B ou enfileirar outra execução. Após liberar a barreira, a primeira execução termina com a versão que a iniciou. |
| `timeout-persistente` | A aplicação segura a resposta por mais tempo que o timeout configurado em todas as tentativas. | O Drogon registra duas tentativas com `TIMEOUT` e o estado terminal `falhou`, de acordo com a política de teste abaixo. |

## Versões do monorepo e configuração

Use a branch `main` do monorepo de teste. **A** representa o commit inicial, que encontra somente o seletor `pedidos`. **B** representa o commit com a correção candidata, que encontra `pedidos` e `pedidos-v2`. Registre os SHAs reais gerados pela fixture e use-os ao preencher `versao_executada`. Em dublês sem Git, use `A` e `B` como identificadores de versão.

```yaml
relogio:
  antes_do_disparo: '2026-12-03T09:59:59-03:00'
  disparo: '2026-12-03T10:00:00-03:00'
  fuso: America/Sao_Paulo
instancia:
  automacoes_habilitadas: [extrair-pedidos]
  agendador_ativo: true
  agenda:
    frequencia: diaria
    horario_local: '10:00:00'
  limite_execucoes_simultaneas: 1
  maximo_tentativas: 2
  timeout_por_tentativa_segundos: 2
monitor:
  branch: main
  maximo_tentativas: 2
corretor:
  branch_base: main
  limite_correcoes_simultaneas: 1
  maximo_tentativas: 2
politica_de_teste:
  execucao:
    repetir: [TIMEOUT, APLICACAO_INDISPONIVEL]
    abrir_issue: [ELEMENTO_AUSENTE]
  monitor:
    repetir: [GIT_TRANSITORIO]
  fornecedor_ia:
    repetir_http: [503]
```

Os nomes acima são chaves da fixture. Mapeie-os para as variáveis de ambiente da implementação quando os nomes definitivos estiverem disponíveis. Conte a tentativa inicial no limite. Para a barreira de concorrência e sincronização, aumente o timeout da fixture para `30` segundos e libere a resposta assim que a condição testada for observada.

### Respostas simuladas do Git

| Fixture | Estado inicial e sequência de respostas | Estado esperado |
| --- | --- | --- |
| `clone-sucesso` | Cópia local ausente, remoto em A, clone bem-sucedido. | Versão disponível A. |
| `remoto-sem-mudanca` | Local A, remoto A, `fetch` bem-sucedido. | Versão disponível A. |
| `remoto-atualizado` | Local A, remoto B, `fetch` e `pull` bem-sucedidos. | Versão disponível B para novas execuções. |
| `fetch-falha` | Local A, remoto B, `fetch` retorna `GIT_TRANSITORIO` nas duas tentativas. | Versão disponível A e erro registrado. |
| `pull-falha` | Local A, remoto B, `fetch` localiza B e `pull` retorna `GIT_TRANSITORIO` nas duas tentativas. | Versão disponível A e erro registrado. |
| `clone-falha` | Cópia local ausente e clone retorna `GIT_TRANSITORIO` nas duas tentativas. | Monorepo indisponível para execução. |
| `git-transitorio` | Local A, remoto B. O primeiro `fetch` falha com `GIT_TRANSITORIO`. A segunda tentativa conclui `fetch` e `pull`. | Versão disponível B após duas tentativas. |

## Exemplos de issues

### Issue #42 válida

**Título** `Extrair pedidos falha após alteração no seletor da tabela`

Para este exemplo de modelo, a issue tem uma seção `Dados da falha` com um bloco YAML. Use `automacao_id`, `execucao_id`, `versao_executada` e `codigo_falha` como campos obrigatórios para o parser de teste. O título e o texto ajudam na triagem. Em um teste com repositório Git real, substitua `A` pelo SHA registrado para a versão A.

````markdown
## Dados da falha

```yaml
automacao_id: extrair-pedidos
execucao_id: cd1d4754-e57a-4162-8f4a-d9ab2df7f107
versao_executada: A
codigo_falha: ELEMENTO_AUSENTE
```

## Como reproduzir

Execute `extrair-pedidos` com `data_referencia` igual a `2026-12-03` e selecione `layout-alterado` na aplicação de teste.

## Resultado observado

A versão A procura `pedidos`. A aplicação devolve `pedidos-v2` e a automação encerra com código de saída 2.

## Resultado esperado

A automação extrai P-1001 e P-1002 em ordem, com valor total de 20000 centavos. O layout original continua aceito.
````

### Variações de entrada e estado no GitHub

Use o corpo da issue #42 como base para as seguintes variações. Substitua o `execucao_id` por um UUID distinto ao carregar mais de uma issue no mesmo teste.

| Issue | Dados e estado inicial | Verificação esperada |
| --- | --- | --- |
| `#42` | Corpo padrão, aberta, sem reserva e sem pull request. | Uma instância do Gendry reserva a issue, marca **Em andamento** e segue para a correção. Quando duas instâncias tentam reservar a issue, só uma obtém a reserva. |
| `#43` | `automacao_id: extrair-pedidos-auditoria`, aberta, sem reserva. | A instância que atende apenas `extrair-pedidos` deixa a issue disponível para outra instância. |
| `#44` | Campo `automacao_id` ausente no bloco YAML. | O parser sinaliza que o identificador não foi fornecido. |
| `#45` | `automacao_id: automacao-inexistente`, aberta. | O Gendry identifica que a automação não está cadastrada antes de editar código. |
| `#46` | Corpo válido, estado **Em revisão**, pull request aberto `#101` vinculado. | O pull request `#101` é o único vinculado após um novo ciclo do Gendry. |
| `#47` | Corpo válido, estado **Em andamento**, reserva da instância `corretor-a`. | `corretor-b` não obtém a reserva enquanto ela estiver válida. Simule a recuperação por um evento de teste depois de definir a política. |

Para as issues `#44` e `#45`, o resultado comum é interromper a preparação da correção antes da edição. A resposta ao autor e a mudança de estado dependem da regra definitiva.

## Correção candidata e dublês de IA

Use este arquivo mínimo na versão A do monorepo de teste, em `automacoes/extrair-pedidos/Seletores.cs`. A automação de referência usa `EhGradePedidos` para escolher a tabela ou o controle.

```csharp
internal static class Seletores
{
    internal static bool EhGradePedidos(string id) => id == "pedidos";
}
```

Esta alteração é o resultado esperado do CLI simulado e o patch devolvido pela API simulada. Ela também pode ser aplicada para preparar o commit B da fixture.

```diff
diff --git a/automacoes/extrair-pedidos/Seletores.cs b/automacoes/extrair-pedidos/Seletores.cs
--- a/automacoes/extrair-pedidos/Seletores.cs
+++ b/automacoes/extrair-pedidos/Seletores.cs
@@ -1,4 +1,4 @@
 internal static class Seletores
 {
-    internal static bool EhGradePedidos(string id) => id == "pedidos";
+    internal static bool EhGradePedidos(string id) => id == "pedidos" || id == "pedidos-v2";
 }
```

| Fixture | Entrada e resposta do dublê | Verificação esperada |
| --- | --- | --- |
| `cli-sucesso` | Recebe o diretório da branch de trabalho da issue #42, aplica o patch nesse diretório e sai com código `0`. | A alteração está na branch reservada. A versão candidata passa com `layout-original` e `layout-alterado`. |
| `api-sucesso` | Devolve HTTP `200`. O dublê do adaptador entrega `resumo: Aceitar os dois seletores` e o patch acima. | O Gendry aplica e valida o mesmo diff. A resposta simulada representa a saída do adaptador do Dracarys. |
| `fornecedor-chave-invalida` | Responde HTTP `401` na primeira chamada. | Falha de autenticação registrada, uma tentativa e zero pull requests na política de teste. |
| `fornecedor-indisponivel` | Responde HTTP `503` nas duas chamadas. | Duas tentativas registradas e zero pull requests. O tratamento da reserva segue a política de recuperação configurada no teste. |

No fluxo bem-sucedido da issue #42, use `corrigir/42-extrair-pedidos` como branch de teste e `#100` como número devolvido pelo dublê do GitHub ao Three-Eyed Raven. Verifique o vínculo com `#42`, o diff de `Seletores.cs`, os resultados da validação dos dois layouts e a transição **Em andamento** → **Em revisão** quando o Gendry recebe a confirmação do monitor.

Para testar o reenvio, descarte a primeira confirmação e devolva o pull request `#100` quando o monitor consultar o GitHub. Para testar a validação do commit, faça a branch apontar para um commit diferente daquele informado na solicitação.

## Exemplos HTTP para integração

### Solicitar execução sob demanda

Use este corpo para `POST /v1/execucoes` com `Idempotency-Key: fixture-ex01-01`.

```json
{
  "automacao_id": "extrair-pedidos",
  "parametros": {
    "data_referencia": "2026-12-03"
  }
}
```

O dublê devolve `202` com `Location: /v1/execucoes/4ed42947-38a3-4bd1-9682-d87f82a1888d`.

```json
{
  "id": "4ed42947-38a3-4bd1-9682-d87f82a1888d"
}
```

Repita a solicitação com a mesma chave e o mesmo corpo dentro da janela de teste. A resposta deve conservar o identificador e a fila deve conter um comando. Com a mesma chave e `data_referencia` igual a `2026-12-02`, espere `409` e `codigo: CONFLITO_IDEMPOTENCIA`.

### Consultar uma execução que gerou a issue #42

Após abrir a issue, `GET /v1/execucoes/cd1d4754-e57a-4162-8f4a-d9ab2df7f107` devolve HTTP `200` com este resultado.

```json
{
  "id": "cd1d4754-e57a-4162-8f4a-d9ab2df7f107",
  "automacao_id": "extrair-pedidos",
  "origem": "manual",
  "status": "falhou",
  "criada_em": "2026-12-03T13:00:00Z",
  "iniciada_em": "2026-12-03T13:00:01Z",
  "finalizada_em": "2026-12-03T13:00:02Z",
  "tentativas": 1,
  "versao_executada": "A",
  "resultado": {
    "resumo": "A tabela de pedidos não foi encontrada.",
    "codigo_saida": 2,
    "falha": {
      "codigo": "ELEMENTO_AUSENTE",
      "mensagem": "O seletor pedidos não existe no layout atual."
    },
    "issue_url": "https://github.example.test/fixtures/automacoes/issues/42"
  }
}
```

### Solicitar validação da versão candidata

Corpo enviado pelo Gendry a `POST /v1/interno/validacoes` sem credenciais de autenticação. Cadastre `candidata-42-01` como referência imutável ao conteúdo da versão B antes da solicitação.

```json
{
  "automacao_id": "extrair-pedidos",
  "issue_numero": 42,
  "versao_candidata_id": "candidata-42-01",
  "perfil_id": "linux-dotnet8-x64",
  "parametros": {
    "data_referencia": "2026-12-03"
  }
}
```

Espere `202` com um novo identificador. Ao consultar o resultado, verifique `origem: validacao`, `versao_executada: candidata-42-01`, `status: concluida` e o resultado de dois pedidos sob `layout-alterado`. Para Windows nativo, use `windows-dotnet8-x64` ao repetir a validação Console.

## Migração de automações .NET Framework

Use uma cópia da automação de referência com commit de origem fixo em uma branch de teste. Configure o horário e o fuso do monorepo para o teste diário e use um perfil .NET moderno de destino compatível com o host. Compare a soma, os identificadores dos pedidos e o código de saída antes e depois da migração.

| Fixture | Preparação |
| --- | --- |
| `winforms-conversivel` | Use uma versão Windows Forms em .NET Framework cuja tela só recebe a data de referência e exibe o resultado. Na variante Console, passe a data por argumento e devolva os mesmos dados. |
| `winforms-com-interacao` | Use uma variante em que o operador precisa selecionar pedidos diretamente na grade, sem entrada equivalente disponível em modo Console. A candidata Windows Forms deve manter a seleção e o resultado no perfil Windows. |
| `dependencia-incompativel` | Configure uma biblioteca referenciada indiretamente que exija uma API exclusiva do .NET Framework, sem alternativa configurada. |
| `publicacao-interrompida` | Persista a tag da candidata validada no repositório de teste, interrompa o agente antes de publicar a release e retome o mesmo ciclo. |
| `resultado-divergente` | Use uma origem Console e uma candidata que compile, mas omita um pedido válido no resultado. |
| `duas-elegiveis` | Cadastre duas automações .NET Framework distintas no mesmo monorepo. Na variante de bloqueio, use `dependencia-incompativel` na automação selecionada. |
| `historico-migracao` | Registre uma tentativa bloqueada com `dependencia-incompativel`. Substitua a dependência em um novo commit, avance o relógio para outro dia, publique a migração e reinicie o agente com o mesmo arquivo SQLite. |

## Combinação das fixtures por cenário

| Cenários | Combinação principal |
| --- | --- |
| EX-01, EX-02, EX-03, EX-04 | A com `layout-original`. Use a variante gráfica no EX-02 e varie o relógio e a habilitação do agendador em EX-03 e EX-04. |
| EX-05, EX-06 | Use o par `extrair-pedidos` e `extrair-pedidos-auditoria` para o filtro. Para incompatibilidade, use uma instância de teste em que o runtime exigido pelo perfil esteja indisponível. |
| EX-07, EX-08, EX-09, EX-10 | Respectivamente `lenta-controlada` com duas datas, `timeout-persistente`, A com `layout-alterado` e `indisponivel`. |
| MO-01, MO-02, MO-03 | Respectivamente `clone-sucesso`, `remoto-sem-mudanca` e `remoto-atualizado` com uma execução A retida pela barreira de `lenta-controlada`. |
| MO-04, MO-05, MO-06 | Respectivamente `fetch-falha` e `pull-falha`, `clone-falha` e `git-transitorio`. |
| MO-07, MO-08 | Use a solicitação da issue #42 com perda da confirmação do PR #100 ou com mudança do commit da branch, respectivamente. |
| CO-01, CO-02, CO-03, CO-04, CO-05 | Issue #42 com uma ou duas instâncias do Gendry, seguida dos casos #46, #43 e #44/#45. |
| CO-06, CO-07, CO-08, CO-09, CO-10 | Validação de `candidata-42-01`, `cli-sucesso`, `api-sucesso`, as duas falhas de fornecedor e a reserva da issue #47. |
| MI-01 | Use `duas-elegiveis`, controle o relógio com duas instâncias e reinicie a instância que obteve a reserva. |
| MI-02, MI-03 | Use `winforms-conversivel` e `winforms-com-interacao`, respectivamente. |
| MI-04, MI-05, MI-06 | Respectivamente `duas-elegiveis` com a selecionada bloqueada, `publicacao-interrompida` e `resultado-divergente`. |
| MI-07 | Use `historico-migracao` e confira os dois registros após o reinício. |
| IN-01, IN-02, IN-03, IN-04, IN-05 | Fluxo A com `layout-alterado` até PR #100. Em seguida, integre B à `main` do repositório de teste e execute novamente. Para homologação, use `layout-original` com os perfis de cada ambiente. Remova a URL do monorepo ou informe `abc` como timeout no teste de configuração. Para o reinício, use Windows Forms e a agenda da fixture. |
| IN-06 | Use uma credencial por agente e confira a permissão de abertura de pull requests no monorepo de teste. |
| IN-07, IN-08 | Prepare uma automação Console com um perfil .NET 10 e informe uma versão correspondente do SDK no build. Na segunda montagem, omita `DRACARYS_DOTNET_SDK_VERSION`. |
