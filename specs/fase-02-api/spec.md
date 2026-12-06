# Fase 02: API HTTP (ASP.NET Core, .NET 11)

## Objetivo
Implementar o contrato `doc/openapi.yaml` 0.1.0 em uma Minimal API sobre .NET 11:
- a criação assíncrona de execuções;
- a consulta pelo identificador;
- a solicitação interna de validação da versão candidata.

A API grava e lê somente o SQLite do Drogon. Ela responde `202 Accepted` com `Location` depois de persistir o comando, e os erros saem em Problem Details com `code`.

## Dependências
Fase 01: o esquema do Drogon em `src/agents/drogon/schema.sql` é a fonte única das tabelas.

## Cenários cobertos
- Os exemplos HTTP de `doc/fixtures-de-teste.md`: solicitar execução, repetir com a mesma chave, conflito de idempotência, consultar a execução que gerou a issue #42 e solicitar validação.
- A parte de API de EX-01 e CO-06. Os cenários completos fecham nas Fases 05 e 08.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F02-E01 | Solução .NET | `src/Dracarys.slnx` |
| F02-E02 | API Minimal em .NET 11 | `src/api/Dracarys.Api/` |
| F02-E03 | Testes de integração (xUnit + `WebApplicationFactory`) | `src/api/Dracarys.Api.Tests/` |
| F02-E04 | Variáveis da API na referência de variáveis | `src/agents/VARIABLES.md` (seção API) |

## Tarefas
- [ ] **F02-T01** Criar `src/Dracarys.slnx`, `Dracarys.Api` (`net11.0`, Minimal APIs, `Microsoft.Data.Sqlite`) e `Dracarys.Api.Tests`. A versão do `Microsoft.Data.Sqlite` é escolhida sem o aviso `NU1903`: a 10.0.0 traz `SQLitePCLRaw.lib.e_sqlite3` 2.1.11, com aviso de segurança alto (GHSA-2m69-gcr7-jv3q), visto na Fase 00. (F02-E01, F02-E02, F02-E03)
- [ ] **F02-T02** Validar a configuração na partida: `DRACARYS_API_DB` (caminho do SQLite do Drogon), `DRACARYS_DATA_DIR`, `DRACARYS_API_IDEMPOTENCY_RETENTION` (duração, padrão `24h`) e `ASPNETCORE_URLS`. Com configuração inválida, a API não inicia e a mensagem cita a variável e o problema, sem o valor. (F02-E02, F02-E04)
- [ ] **F02-T03** Escrever a camada de dados sobre o banco do Drogon:
  - WAL e `busy_timeout`;
  - transação curta por pedido;
  - nenhuma criação de tabela fora dos testes. Os testes aplicam `src/agents/drogon/schema.sql`, copiado como conteúdo do projeto de teste;
  - datas gravadas em UTC no formato `yyyy-MM-ddTHH:mm:ssZ`, sem fração nem offset: o CHECK `command_dates` recusa outra forma, e o Drogon compara `reserved_until` como texto (decisão F01-T07);
  - o esquema não tem `FOREIGN KEY` nem confere o UUID de `id` ou o tamanho mínimo de `automation_id` e `executed_version`: essas regras do contrato ficam na API.
- [ ] **F02-T04** `POST /v1/executions`:
  - JSON malformado devolve 400.
  - Falha de esquema devolve 422: `automation_id` ausente ou vazio, ou propriedade extra.
  - O catálogo vem das tabelas `automation` e `catalog`:
    - Catálogo ainda não carregado devolve 503 `CATALOG_UNAVAILABLE`.
    - Automação inexistente devolve 404 `AUTOMATION_NOT_FOUND`.
    - Automação desabilitada devolve 409 `AUTOMATION_DISABLED`, sem gravar nada.
  - Em caso de sucesso, grava o comando `pending` com origem `manual` e operação `executions` e devolve 202 com `Location: /v1/executions/{id}` e o corpo `{id}`.
- [ ] **F02-T05** Idempotência:
  - A chave `Idempotency-Key`, com 1 a 128 caracteres, vale por operação.
  - O corpo passa por canonização JSON e SHA-256.
  - Dentro da janela de retenção, a mesma chave com o mesmo conteúdo devolve o id original. A mesma chave com outro conteúdo devolve 409 `IDEMPOTENCY_CONFLICT`.
  - Uma restrição única em `(operation, idempotency_key)` garante isso sob concorrência.
  - O índice único não distingue a janela de retenção. Antes de reutilizar uma chave vencida, a API anula `idempotency_key`, `content_hash` e `key_expires_at` da linha antiga, na mesma transação (decisão F01-T07).
- [ ] **F02-T06** `GET /v1/executions/{execution_id}`:
  - Um id que não é UUID devolve 422.
  - Um id inexistente devolve 404.
  - Em caso de sucesso, devolve 200 com o esquema `Execution`:
    - os campos opcionais só aparecem quando existem;
    - `finished_at` e `result` aparecem quando o status é terminal;
    - `result.failure` aparece quando o status é `failed`.
  - Uma execução que falhou devolve 200.
- [ ] **F02-T07** `POST /v1/internal/validations`:
  - Os campos obrigatórios devolvem 422 se faltarem.
  - Automação inexistente devolve 404, e candidata inexistente também: a candidata existe se `DRACARYS_DATA_DIR/candidates/<id>.tar` existir.
  - Perfil inexistente ou incompatível com a automação devolve 422 `PROFILE_INCOMPATIBLE`.
  - Automação desabilitada devolve 409.
  - A idempotência funciona como em F02-T05, na operação `validations`.
  - Em caso de sucesso, grava o comando com origem `validation`, `candidate_version_id`, `profile_id`, `issue_number` e `parameters` e devolve 202.
- [ ] **F02-T08** Problem Details (RFC 9457):
  - `type` é `urn:dracarys:problem:<slug>`;
  - os campos são `title`, `status`, `code` e `detail`, sem dados internos;
  - o content type é `application/problem+json`.
  - Uma falha de I/O no SQLite devolve 503 `PERSISTENCE_UNAVAILABLE`.
- [ ] **F02-T09** Testes de contrato: validar as respostas contra os esquemas de `doc/openapi.yaml` com um validador de JSON Schema, cobrindo `Execution`, `ExecutionAccepted` e `Problem`.
- [ ] **F02-T10** Testes dos exemplos das fixtures:
  - `fixture-ex01-01`: 202, depois a repetição que devolve o mesmo id e mantém um comando na fila, depois 409 com a data `2026-12-02`;
  - a consulta da execução `cd1d4754-…` gravada como `failed` com `issue_url`;
  - a validação de `candidate-42-01`.
- [ ] **F02-T11** Documentar as variáveis da API em `VARIABLES.md` e acrescentar à `solucao.md` a decisão sobre a janela padrão de retenção da idempotência. (F02-E04)

## Resultado esperado
`dotnet test src/Dracarys.slnx` passa. A API aceita execuções e validações, devolve o estado gravado pelo Drogon e segue o contrato OpenAPI, incluindo os códigos de erro estáveis.

## Critérios de aceite
- **F02-CA01**
  - Dado o catálogo com `extract-orders` habilitada,
  - quando se envia `POST /v1/executions` com `Idempotency-Key: fixture-ex01-01` e o corpo da fixture,
  - então a resposta é 202 com `Location: /v1/executions/{id}` e o corpo `{id}`, e o SQLite tem um comando `pending` de origem `manual`.
- **F02-CA02**
  - Dada a mesma chave e o mesmo corpo dentro da janela,
  - quando se repete o pedido,
  - então o id é o mesmo e a fila continua com um comando.
- **F02-CA03**
  - Dada a mesma chave com `reference_date: 2026-12-02`,
  - quando se envia,
  - então a resposta é 409 `application/problem+json` com `code: IDEMPOTENCY_CONFLICT`.
- **F02-CA04**
  - Dada a automação `extract-orders-audit` desabilitada,
  - quando se solicita a execução,
  - então a resposta é 409 `AUTOMATION_DISABLED` e nenhum comando é gravado.
- **F02-CA05**
  - Dados uma automação inexistente, um JSON malformado e um corpo sem `automation_id`,
  - quando enviados,
  - então as respostas são 404, 400 e 422, respectivamente, todas em Problem Details com `code`.
- **F02-CA06**
  - Dados comandos gravados como `pending`, `succeeded` e `failed`, como nos exemplos do OpenAPI,
  - quando consultados,
  - então as respostas são 200 e validam contra o esquema `Execution`, com as regras condicionais.
- **F02-CA07**
  - Dados um id inexistente e um id que não é UUID,
  - quando consultados,
  - então as respostas são 404 e 422.
- **F02-CA08**
  - Dada a candidata `candidate-42-01` registrada,
  - quando o corpo da fixture é enviado a `POST /v1/internal/validations`, sem autenticação,
  - então a resposta é 202 e a consulta mostra `origin: validation`.
  - Sem o arquivo da candidata, a resposta é 404.
- **F02-CA09**
  - Dado o catálogo não carregado ou o banco inacessível,
  - quando se solicita uma execução,
  - então a resposta é 503 com o `code` correspondente.
- **F02-CA10**
  - Dado `DRACARYS_API_DB` ausente,
  - quando a API inicia,
  - então ela termina com erro, e a mensagem cita a variável.
- **F02-CA11**
  - Dados 20 pedidos simultâneos com a mesma chave e o mesmo corpo,
  - quando processados,
  - então existe um único comando e todos recebem o mesmo id.

## Verificação
```sh
dotnet test src/Dracarys.slnx --filter "FullyQualifiedName~Dracarys.Api"
```

## Fora do escopo e pendências
- O processamento dos comandos (Fase 05).
- A imagem e a implantação da API (Fases 05 e 10).
- A API não tem autenticação: se o ambiente exigir, ela ocorre no gateway externo, como prevê a `solucao.md`.
