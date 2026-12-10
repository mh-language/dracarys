# Visão geral

O Dracarys organiza um monorepo de automações .NET legadas no GitHub. Nesta etapa, o único agente é o **Three-Eyed Raven**. Ele mantém uma cópia sincronizada do monorepo e classifica cada automação que ainda não tem classificação. A classificação chega ao monorepo em um pull request, e uma pessoa da equipe decide o merge.

O escopo começou pequeno de propósito, em 2026-12-09, e cresce conforme a demanda. O desenho anterior, com execução, correção e migração das automações, está em `~/dev/dracarys-backup`.

## Escopo

### Incluído
- Sincronização da branch configurada do monorepo em uma cópia local, com tentativas e registro de cada ciclo.
- Classificação determinística de cada automação ainda não classificada, a partir do seu `.csproj`.
- Geração do índice `dracarys.json` da raiz, dos perfis e do manifesto `dracarys.json` de cada automação classificada.
- Entrega da classificação em um único pull request aberto por vez.
- Registro dos ciclos no SQLite do Raven e no log.

### Fora do escopo
- Executar, corrigir ou migrar automações.
- API HTTP, notificações entre agentes, empacotamento e instalação.
- Classificação por IA.
- Reclassificar uma automação que já tem manifesto.

Uma capacidade nova entra por decisão do usuário, como uma fase nova em `specs/`.

## Tecnologias

| Item | Uso |
|---|---|
| MHL 3.5.1 | O Raven, as ferramentas comuns e os testes MHL, em `src/agents/`. |
| `mhl.data.sqlite` 1.0.1 | O banco do Raven. |
| Git | A cópia local, a leitura dos objetos e a publicação da branch da classificação. |
| GitHub REST API | A consulta, a abertura e a atualização do pull request. |
| C# (.NET 10) | Só os dublês de teste, em `src/tests/`: o FakeGitHub e os testes dele. |

## Monorepo

O Raven conhece esta estrutura, a partir da raiz do monorepo:

```text
dracarys.json                      índice, criado pelo Raven quando falta
profiles/<perfil>.json             um arquivo por perfil
automation/<id>/                   a pasta de uma automação
automation/<id>/dracarys.json      o manifesto da automação: a classificação
automation/<id>/**/*.csproj        os projetos da automação
```

- **Automação.** Cada pasta filha direta de `automation/` é uma automação, e o nome da pasta é o seu `id`. O `id` segue `^[A-Za-z0-9][A-Za-z0-9._-]*$`.
- **Classificada.** Uma automação está classificada quando a pasta dela tem `dracarys.json`. O Raven nunca altera um manifesto que já existe.
- **Pendente.** Uma automação sem `dracarys.json` está pendente, e o Raven tenta classificá-la a cada ciclo.

## Contrato

Os três arquivos são JSON, com exatamente os campos abaixo. O Raven os grava com recuo de dois espaços, os campos na ordem das tabelas e uma quebra de linha no fim. A versão em inglês do contrato, para quem mantém o monorepo, fica em `src/tests/test-monorepo/AUTOMATION-CONTRACT.md`.

**Índice `dracarys.json`, na raiz.**

| Campo | Conteúdo |
|---|---|
| `automations` | Objeto do `id` da automação para o caminho do manifesto, `automation/<id>/dracarys.json`. |
| `profiles` | Objeto do `id` do perfil para o caminho do arquivo, `profiles/<perfil>.json`. |

As chaves dos dois objetos ficam em ordem alfabética. O Raven acrescenta entradas e mantém as que já existem.

**Manifesto `automation/<id>/dracarys.json`.**

| Campo | Conteúdo |
|---|---|
| `id` | O nome da pasta. |
| `kind` | `console` ou `winforms`. |
| `profile` | O `id` do perfil, uma chave de `profiles` no índice. |
| `project` | O caminho do projeto executável, relativo à pasta da automação, com `/`. |

**Perfil `profiles/<perfil>.json`.**

| Campo | Conteúdo |
|---|---|
| `os` | `windows` ou `linux`. |
| `architecture` | `x86`, `x64` ou `arm64`. |
| `runtime` | O framework e a versão: `.NETFramework 4.8`, `Microsoft.NETCore.App 8.0` ou `Microsoft.WindowsDesktop.App 8.0`. |
| `build_tool` | `msbuild` ou `dotnet`. |
| `requires_desktop` | `true` para Windows Forms. |

## Regras de classificação

O Raven lê os projetos da versão disponível sem compilar nada. O MHL não tem leitor de XML, então a leitura é textual e só cobre as formas abaixo. Uma automação que as regras não resolvem fica pendente, sem arquivo gerado, com o código do motivo.

1. **Projeto.** Entre os `*.csproj` da pasta e das subpastas, fora de `bin/` e `obj/`, o projeto da automação é o único com `OutputType` `Exe` ou `WinExe`. Nenhum dá `NO_EXECUTABLE_PROJECT`, e mais de um dá `SEVERAL_EXECUTABLE_PROJECTS`.
2. **Propriedades.** Valem os `PropertyGroup` sem `Condition` e, por cima deles, os que têm `Release` na `Condition`. Um valor com `$(` dá `UNREADABLE_PROJECT`.
3. **Estilo.** O projeto é SDK-style quando a raiz `<Project>` tem o atributo `Sdk`. Senão, é legado.
4. **Framework.**

   | Projeto | Propriedade | Framework |
   |---|---|---|
   | Legado | `TargetFrameworkVersion` `vX.Y` ou `vX.Y.Z` | .NET Framework X.Y[.Z] |
   | SDK-style | `TargetFramework` `net20` a `net481` | .NET Framework (`net48` é 4.8, `net472` é 4.7.2) |
   | SDK-style | `TargetFramework` `netcoreappX.Y` | .NET Core X.Y |
   | SDK-style | `TargetFramework` `netX.Y`, X ≥ 5, com sufixo de plataforma opcional, como `-windows` | .NET X.Y |

   Sem framework, o código é `NO_TARGET_FRAMEWORK`. `TargetFrameworks`, no plural, dá `SEVERAL_TARGET_FRAMEWORKS`, e qualquer outro valor dá `UNSUPPORTED_TARGET_FRAMEWORK`.
5. **Tipo.**
   - `winforms` quando `UseWindowsForms` é `true` ou quando o projeto referencia `System.Windows.Forms`.
   - `console` nos demais casos.

   `UseWPF` `true`, ou uma referência a `PresentationFramework`, dá `UNSUPPORTED_UI`.
6. **Sistema.**
   - `windows` para .NET Framework, para `winforms` e para um framework com sufixo `-windows`.
   - `linux` nos demais casos.
7. **Runtime.**
   - .NET Framework: `.NETFramework X.Y[.Z]`.
   - .NET Core e .NET moderno: `Microsoft.WindowsDesktop.App X.Y` para `winforms` e `Microsoft.NETCore.App X.Y` nos demais casos.
8. **Ferramenta de build.** `msbuild` para projeto legado e `dotnet` para SDK-style.
9. **Arquitetura.**
   - `PlatformTarget` `x86`, `x64` ou `ARM64` dá `x86`, `x64` ou `arm64`.
   - Com `AnyCPU` ou sem `PlatformTarget`, um projeto .NET Framework com `Prefer32Bit` `true` roda em `x86`. Os demais rodam em `x64`.
   - Outro valor dá `UNSUPPORTED_ARCHITECTURE`.
10. **Perfil.** O `id` do perfil é `<os>-<framework>-<architecture>-<build_tool>`, com `-desktop` no fim quando `requires_desktop` é `true`. O framework vai na forma curta: `net48`, `net472`, `netcoreapp3.1` ou `net8.0`. Por exemplo, `windows-net48-x86-msbuild-desktop` e `linux-net8.0-x64-dotnet`. Cada combinação de campos tem um único `id`. Um perfil que o índice já lista é reaproveitado como está.
11. **Índice.**
    - Sem índice, o Raven cria um.
    - Com um índice que não é um objeto JSON com `automations` e `profiles`, nenhum arquivo é gerado no ciclo, e o código é `INVALID_INDEX`.
    - Uma entrada de `automations` que já existe para o `id` com outro caminho dá `INDEX_CONFLICT` só para essa automação.

## Pull request da classificação

- **Branch e base.** A classificação fica na branch `dracarys/classification`, com base em `RAVEN_BRANCH`. Há no máximo um pull request aberto dessa branch.
- **Conteúdo.** Um único commit sobre a versão disponível acrescenta, para as automações classificadas no ciclo, os manifestos, os perfis novos e o índice atualizado.
- **Abrir.** Sem pull request aberto, o Raven publica a branch e abre um.
- **Atualizar.** Com o pull request aberto, o Raven refaz o commit e atualiza a branch e a descrição quando o conteúdo gerado ou a versão disponível mudou. Sem mudança, não faz nada.
- **Recusado.** Um pull request fechado sem merge não é reaberto enquanto o conteúdo gerado for o mesmo. Uma mudança no conteúdo, como uma automação pendente nova, abre outro.
- **Merge.** Depois do merge, a sincronização traz os manifestos, nada fica pendente e o ciclo não faz nada.
- **Descrição.** O pull request lista as automações classificadas, com tipo, perfil e projeto, os perfis novos e as automações deixadas de fora, com o motivo.
- **Falhas.** Uma falha do push ou do GitHub fica registrada, e o próximo ciclo tenta de novo. A sincronização não depende da classificação.

## Passo a passo do Three-Eyed Raven

1. **Validar a configuração** na partida. Uma variável ausente ou inválida impede o início, e a mensagem cita o nome da variável, nunca o valor.
2. **Sincronizar** a branch `RAVEN_BRANCH`:
   - clone na primeira vez;
   - nas seguintes, `fetch` e, quando o remoto mudou, `pull --ff-only`;
   - até `RAVEN_MAX_ATTEMPTS` tentativas, cada uma limitada por `RAVEN_ATTEMPT_TIMEOUT`, repetindo só a operação que falhou;
   - em caso de sucesso, o commit fica em `refs/dracarys/available`. Uma falha mantém a última versão válida.
3. **Classificar** a versão disponível, quando a sincronização do ciclo terminou com sucesso: procurar as automações pendentes, aplicar as regras, gerar os arquivos e abrir ou atualizar o pull request.
4. **Registrar** o ciclo de sincronização e o de classificação no SQLite e no log.
5. **Esperar** `RAVEN_INTERVAL` e voltar ao passo 2.

```mermaid
sequenceDiagram
    participant Raven as Three-Eyed Raven
    participant Copia as Cópia local
    participant GitHub
    participant DB as SQLite do Raven

    Raven->>GitHub: clone, fetch ou pull da RAVEN_BRANCH
    Raven->>Copia: refs/dracarys/available no commit sincronizado
    Raven->>DB: ciclo de sincronização
    Raven->>Copia: lê automation/*, os manifestos, o índice e os .csproj
    alt há automações classificadas no ciclo
        Raven->>GitHub: push da branch dracarys/classification
        Raven->>GitHub: abre ou atualiza o pull request
    end
    Raven->>DB: ciclo de classificação
```

## Configuração

As variáveis estão em [`src/agents/VARIABLES.md`](../src/agents/VARIABLES.md). A classificação não acrescenta variáveis:
- `RAVEN_GITHUB_TOKEN` passa a publicar a branch e a abrir o pull request;
- `DRACARYS_MONOREPO` e `GITHUB_API_URL` localizam o repositório na API.

O token precisa de leitura e escrita de conteúdo e de escrita de pull requests.

## Restrições
- **Revisão humana.** Toda mudança no monorepo passa por um pull request revisado por uma pessoa. O Raven nunca escreve na branch `RAVEN_BRANCH`.
- **Credencial.** O token do GitHub nunca vai para argv, log ou checkpoint.
- **Cópia local.** Só o Raven escreve nela, e a classificação não altera a árvore de trabalho.
