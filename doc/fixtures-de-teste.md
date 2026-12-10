# Fixtures de teste do Dracarys

Os dados dos [cenários de teste](cenarios-de-teste.md). O monorepo de teste é montado por `src/tests/test-monorepo/build.mh` em repositórios bare, servidos pelo FakeGitHub. Cada cenário usa um banco SQLite vazio.

## Configuração do Raven nos testes

```yaml
monitor:
  branch: main
  max_attempts: 2
test_policy:
  monitor:
    retry: [GIT_TRANSIENT]
```

As chaves correspondem a `RAVEN_BRANCH`, `RAVEN_MAX_ATTEMPTS` e `RAVEN_RETRY_FAILURES`. A tentativa inicial conta no limite.

O FakeGitHub atende o Raven com o token `token-raven`. Ele tem os escopos `contents:write`, para clone, fetch e push, e `pulls`, para ler, criar e editar pull requests. O repositório de cada cenário é `fixtures/<cenário>`.

## Versões A e B do monorepo de sincronização

Os cenários MO usam dois commits da branch `main`. **A** é o commit inicial. **B** é A com a alteração abaixo em um arquivo. Os SHAs reais ficam no `fixture.json` gerado pelo construtor.

Este é o arquivo na versão A:

```csharp
internal static class Selectors
{
    internal static bool IsOrdersGrid(string id) => id == "orders";
}
```

B aplica este diff:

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

### Respostas simuladas do Git

| Fixture | Estado inicial e sequência de respostas | Estado esperado |
| --- | --- | --- |
| `clone-success` | Cópia local ausente, remoto em A, clone bem-sucedido. | Versão disponível A. |
| `remote-unchanged` | Local A, remoto A, `fetch` bem-sucedido. | Versão disponível A. |
| `remote-updated` | Local A, remoto B, `fetch` e `pull` bem-sucedidos. | Versão disponível B. |
| `fetch-failure` | Local A, remoto B, `fetch` retorna `GIT_TRANSIENT` nas duas tentativas. | Versão disponível A e erro registrado. |
| `pull-failure` | Local A, remoto B, `fetch` localiza B e `pull` retorna `GIT_TRANSIENT` nas duas tentativas. | Versão disponível A e erro registrado. |
| `clone-failure` | Cópia local ausente e clone retorna `GIT_TRANSIENT` nas duas tentativas. | Monorepo indisponível. |
| `git-transient` | Local A, remoto B. O primeiro `fetch` falha com `GIT_TRANSIENT`. A segunda tentativa conclui `fetch` e `pull`. | Versão disponível B após duas tentativas. |

## Automações da classificação

Cada automação é uma pasta `automation/<id>/` com projetos que não precisam compilar: as regras só leem o texto dos `.csproj`. A coluna "Propriedades" lista o que o `.csproj` declara. Num projeto legado, as propriedades ficam no `PropertyGroup` sem condição, salvo quando a linha diz outra coisa.

| Pasta | Projetos | Propriedades | Resultado esperado |
| --- | --- | --- | --- |
| `legacy-console` | `LegacyConsole.csproj`, legado | `OutputType` `Exe`, `TargetFrameworkVersion` `v4.8`, `PlatformTarget` `AnyCPU`, `Prefer32Bit` `true` | `console`, `windows-net48-x86-msbuild` |
| `legacy-winforms` | `LegacyWinForms.csproj`, legado | `OutputType` `WinExe`, `TargetFrameworkVersion` `v4.7.2`, `PlatformTarget` `x86`, `<Reference Include="System.Windows.Forms" />` | `winforms`, `windows-net472-x86-msbuild-desktop` |
| `legacy-release-x64` | `LegacyRelease.csproj`, legado | sem condição: `OutputType` `Exe`, `TargetFrameworkVersion` `v4.6.1`, `PlatformTarget` `AnyCPU`; no grupo `Release\|AnyCPU`: `PlatformTarget` `x64` | `console`, `windows-net461-x64-msbuild` |
| `sdk-console` | `SdkConsole.csproj`, SDK-style | `OutputType` `Exe`, `TargetFramework` `net8.0` | `console`, `linux-net8.0-x64-dotnet` |
| `sdk-console-twin` | `App/App.csproj`, SDK-style, e `Shared/Shared.csproj`, biblioteca | `App`: `OutputType` `Exe`, `TargetFramework` `net8.0`; `Shared`: sem `OutputType` | `console`, `linux-net8.0-x64-dotnet`, projeto `App/App.csproj` |
| `sdk-winforms` | `SdkWinForms.csproj`, SDK-style | `OutputType` `WinExe`, `TargetFramework` `net8.0-windows`, `UseWindowsForms` `true` | `winforms`, `windows-net8.0-x64-dotnet-desktop` |
| `classified` | `Classified.csproj`, legado, com `dracarys.json` | `OutputType` `Exe`, `TargetFrameworkVersion` `v4.8` | já classificada: manifesto com o perfil `windows-net48-x86-msbuild` |
| `two-executables` | `A/A.csproj` e `B/B.csproj`, SDK-style | os dois com `OutputType` `Exe`, `TargetFramework` `net8.0` | `SEVERAL_EXECUTABLE_PROJECTS` |
| `library-only` | `Lib.csproj`, SDK-style | `TargetFramework` `net8.0`, sem `OutputType` | `NO_EXECUTABLE_PROJECT` |
| `multi-target` | `Multi.csproj`, SDK-style | `OutputType` `Exe`, `TargetFrameworks` `net48;net8.0` | `SEVERAL_TARGET_FRAMEWORKS` |
| `wpf` | `Wpf.csproj`, SDK-style | `OutputType` `WinExe`, `TargetFramework` `net8.0-windows`, `UseWPF` `true` | `UNSUPPORTED_UI` |
| `property-reference` | `Ref.csproj`, SDK-style | `OutputType` `Exe`, `TargetFramework` `$(DefaultTargetFramework)` | `UNREADABLE_PROJECT` |

Os perfis esperados:

| Perfil | `os` | `architecture` | `runtime` | `build_tool` | `requires_desktop` |
| --- | --- | --- | --- | --- | --- |
| `windows-net48-x86-msbuild` | `windows` | `x86` | `.NETFramework 4.8` | `msbuild` | `false` |
| `windows-net472-x86-msbuild-desktop` | `windows` | `x86` | `.NETFramework 4.7.2` | `msbuild` | `true` |
| `windows-net461-x64-msbuild` | `windows` | `x64` | `.NETFramework 4.6.1` | `msbuild` | `false` |
| `linux-net8.0-x64-dotnet` | `linux` | `x64` | `Microsoft.NETCore.App 8.0` | `dotnet` | `false` |
| `windows-net8.0-x64-dotnet-desktop` | `windows` | `x64` | `Microsoft.WindowsDesktop.App 8.0` | `dotnet` | `true` |

Os códigos que estas pastas não exercitam são cobertos pelos testes das regras: `NO_TARGET_FRAMEWORK`, `UNSUPPORTED_TARGET_FRAMEWORK`, `UNSUPPORTED_ARCHITECTURE`, `INVALID_AUTOMATION_ID`, `INDEX_CONFLICT` e `INVALID_INDEX`.

## Combinação das fixtures por cenário

| Cenário | Automações em `main` | Índice e perfis em `main` | Estado do GitHub |
| --- | --- | --- | --- |
| CL-01 | `legacy-console` | sem índice | sem pull request |
| CL-02 | `legacy-winforms` | sem índice | sem pull request |
| CL-03 | `sdk-console`, `sdk-winforms` | sem índice | sem pull request |
| CL-04 | `sdk-console`, `sdk-console-twin`, `legacy-console`, `classified` | índice com `classified` e `windows-net48-x86-msbuild` | sem pull request |
| CL-05 | `classified`, `sdk-console` | índice com `classified` e `windows-net48-x86-msbuild` | sem pull request |
| CL-06 | `two-executables`, `library-only`, `multi-target`, `wpf`, `property-reference`, `sdk-console` | sem índice | sem pull request |
| CL-07 | `classified` | índice com `classified` e `windows-net48-x86-msbuild` | sem pull request |
| CL-08 | `sdk-console` | sem índice | pull request aberto pelo ciclo anterior |
| CL-09 | `sdk-console`; depois, um commit novo em `main` acrescenta `sdk-winforms` | sem índice | pull request aberto pelo ciclo anterior |
| CL-10 | `sdk-console` | sem índice | pull request aberto, com merge pelo `/_control` |
| CL-11 | `sdk-console`; depois, um commit novo em `main` acrescenta `sdk-winforms` | sem índice | pull request fechado sem merge pelo `/_control` |
| CL-12 | `sdk-console` | `dracarys.json` com `{"automations": []}` | sem pull request |
| CL-13 | `sdk-console` | sem índice | `POST /pulls` responde HTTP 503 uma vez |
