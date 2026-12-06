# Fase 02: API HTTP (ASP.NET Core, .NET 11)

## Objetivo
Implementar o contrato `doc/openapi.yaml` 0.1.0 em uma Minimal API sobre .NET 11:
- a criação assíncrona de execuções;
- a consulta pelo identificador;
- a solicitação interna de validação da versão candidata.

A API grava e lê somente o SQLite do Drogon. Ela responde `202 Accepted` com `Location` depois de persistir o comando, e os erros saem em Problem Details com `codigo`.

## Dependências
Fase 01: o esquema do Drogon em `src/agentes/drogon/esquema.sql` é a fonte única das tabelas.

## Cenários cobertos
- Os exemplos HTTP de `doc/fixtures-de-teste.md`: solicitar execução, repetir com a mesma chave, conflito de idempotência, consultar a execução que gerou a issue #42 e solicitar validação.
- A parte de API de EX-01 e CO-06. Os cenários completos fecham nas Fases 05 e 08.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F02-E01 | Solução .NET | `src/Dracarys.slnx` |
| F02-E02 | API Minimal em .NET 11 | `src/api/Dracarys.Api/` |
| F02-E03 | Testes de integração (xUnit + `WebApplicationFactory`) | `src/api/Dracarys.Api.Tests/` |
| F02-E04 | Variáveis da API na referência de variáveis | `src/agentes/VARIAVEIS.md` (seção API) |

## Tarefas
- [ ] **F02-T01** Criar `src/Dracarys.slnx`, `Dracarys.Api` (`net11.0`, Minimal APIs, `Microsoft.Data.Sqlite`) e `Dracarys.Api.Tests`. A versão do `Microsoft.Data.Sqlite` é escolhida sem o aviso `NU1903`: a 10.0.0 traz `SQLitePCLRaw.lib.e_sqlite3` 2.1.11, com aviso de segurança alto (GHSA-2m69-gcr7-jv3q), visto na Fase 00. (F02-E01, F02-E02, F02-E03)
- [ ] **F02-T02** Validar a configuração na partida: `DRACARYS_API_BANCO` (caminho do SQLite do Drogon), `DRACARYS_DADOS`, `DRACARYS_API_IDEMPOTENCIA_RETENCAO` (duração, padrão `24h`) e `ASPNETCORE_URLS`. Com configuração inválida, a API não inicia e a mensagem cita a variável e o problema, sem o valor. (F02-E02, F02-E04)
- [ ] **F02-T03** Escrever a camada de dados sobre o banco do Drogon:
  - WAL e `busy_timeout`;
  - transação curta por pedido;
  - nenhuma criação de tabela fora dos testes. Os testes aplicam `src/agentes/drogon/esquema.sql`, copiado como conteúdo do projeto de teste.
- [ ] **F02-T04** `POST /v1/execucoes`:
  - JSON malformado devolve 400.
  - Falha de esquema devolve 422: `automacao_id` ausente ou vazio, ou propriedade extra.
  - O catálogo vem das tabelas `automacao` e `catalogo`:
    - Catálogo ainda não carregado devolve 503 `CATALOGO_INDISPONIVEL`.
    - Automação inexistente devolve 404 `AUTOMACAO_NAO_ENCONTRADA`.
    - Automação desabilitada devolve 409 `AUTOMACAO_DESABILITADA`, sem gravar nada.
  - Em caso de sucesso, grava o comando `pendente` com origem `manual` e operação `execucoes` e devolve 202 com `Location: /v1/execucoes/{id}` e o corpo `{id}`.
- [ ] **F02-T05** Idempotência:
  - A chave `Idempotency-Key`, com 1 a 128 caracteres, vale por operação.
  - O corpo passa por canonização JSON e SHA-256.
  - Dentro da janela de retenção, a mesma chave com o mesmo conteúdo devolve o id original. A mesma chave com outro conteúdo devolve 409 `CONFLITO_IDEMPOTENCIA`.
  - Uma restrição única em `(operacao, chave_idempotencia)` garante isso sob concorrência.
- [ ] **F02-T06** `GET /v1/execucoes/{execucao_id}`:
  - Um id que não é UUID devolve 422.
  - Um id inexistente devolve 404.
  - Em caso de sucesso, devolve 200 com o esquema `Execucao`:
    - os campos opcionais só aparecem quando existem;
    - `finalizada_em` e `resultado` aparecem quando o status é terminal;
    - `resultado.falha` aparece quando o status é `falhou`.
  - Uma execução que falhou devolve 200.
- [ ] **F02-T07** `POST /v1/interno/validacoes`:
  - Os campos obrigatórios devolvem 422 se faltarem.
  - Automação inexistente devolve 404, e candidata inexistente também: a candidata existe se `DRACARYS_DADOS/candidatas/<id>.tar` existir.
  - Perfil inexistente ou incompatível com a automação devolve 422 `PERFIL_INCOMPATIVEL`.
  - Automação desabilitada devolve 409.
  - A idempotência funciona como em F02-T05, na operação `validacoes`.
  - Em caso de sucesso, grava o comando com origem `validacao`, `versao_candidata_id`, `perfil_id`, `issue_numero` e `parametros` e devolve 202.
- [ ] **F02-T08** Problem Details (RFC 9457):
  - `type` é `urn:dracarys:problema:<slug>`;
  - os campos são `title`, `status`, `codigo` e `detail`, sem dados internos;
  - o content type é `application/problem+json`.
  - Uma falha de I/O no SQLite devolve 503 `PERSISTENCIA_INDISPONIVEL`.
- [ ] **F02-T09** Testes de contrato: validar as respostas contra os esquemas de `doc/openapi.yaml` com um validador de JSON Schema, cobrindo `Execucao`, `ExecucaoAceita` e `Problema`.
- [ ] **F02-T10** Testes dos exemplos das fixtures:
  - `fixture-ex01-01`: 202, depois a repetição que devolve o mesmo id e mantém um comando na fila, depois 409 com a data `2026-12-02`;
  - a consulta da execução `cd1d4754-…` gravada como `falhou` com `issue_url`;
  - a validação de `candidata-42-01`.
- [ ] **F02-T11** Documentar as variáveis da API em `VARIAVEIS.md` e acrescentar à `solucao.md` a decisão sobre a janela padrão de retenção da idempotência. (F02-E04)

## Resultado esperado
`dotnet test src/Dracarys.slnx` passa. A API aceita execuções e validações, devolve o estado gravado pelo Drogon e segue o contrato OpenAPI, incluindo os códigos de erro estáveis.

## Critérios de aceite
- **F02-CA01**
  - Dado o catálogo com `extrair-pedidos` habilitada,
  - quando se envia `POST /v1/execucoes` com `Idempotency-Key: fixture-ex01-01` e o corpo da fixture,
  - então a resposta é 202 com `Location: /v1/execucoes/{id}` e o corpo `{id}`, e o SQLite tem um comando `pendente` de origem `manual`.
- **F02-CA02**
  - Dada a mesma chave e o mesmo corpo dentro da janela,
  - quando se repete o pedido,
  - então o id é o mesmo e a fila continua com um comando.
- **F02-CA03**
  - Dada a mesma chave com `data_referencia: 2026-12-02`,
  - quando se envia,
  - então a resposta é 409 `application/problem+json` com `codigo: CONFLITO_IDEMPOTENCIA`.
- **F02-CA04**
  - Dada a automação `extrair-pedidos-auditoria` desabilitada,
  - quando se solicita a execução,
  - então a resposta é 409 `AUTOMACAO_DESABILITADA` e nenhum comando é gravado.
- **F02-CA05**
  - Dados uma automação inexistente, um JSON malformado e um corpo sem `automacao_id`,
  - quando enviados,
  - então as respostas são 404, 400 e 422, respectivamente, todas em Problem Details com `codigo`.
- **F02-CA06**
  - Dados comandos gravados como `pendente`, `concluida` e `falhou`, como nos exemplos do OpenAPI,
  - quando consultados,
  - então as respostas são 200 e validam contra o esquema `Execucao`, com as regras condicionais.
- **F02-CA07**
  - Dados um id inexistente e um id que não é UUID,
  - quando consultados,
  - então as respostas são 404 e 422.
- **F02-CA08**
  - Dada a candidata `candidata-42-01` registrada,
  - quando o corpo da fixture é enviado a `POST /v1/interno/validacoes`, sem autenticação,
  - então a resposta é 202 e a consulta mostra `origem: validacao`.
  - Sem o arquivo da candidata, a resposta é 404.
- **F02-CA09**
  - Dado o catálogo não carregado ou o banco inacessível,
  - quando se solicita uma execução,
  - então a resposta é 503 com o `codigo` correspondente.
- **F02-CA10**
  - Dado `DRACARYS_API_BANCO` ausente,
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
