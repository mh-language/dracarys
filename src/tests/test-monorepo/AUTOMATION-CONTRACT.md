# Automation contract

This contract binds Drogon to every automation of the monorepo: the reference
automations of this test monorepo and the real ones. An index at the root of
the monorepo, `dracarys.json`, lists the automations and the execution
profiles. Each automation lives in its own folder, with its manifest, and
references one execution profile. This test monorepo keeps each automation in
`automations/<id>/dracarys.json` and each profile in `profiles/<profile>.json`,
but the index may point anywhere in the monorepo.

The names below are contract names. Their Portuguese counterparts are listed in
`doc/glossario.md` of the Dracarys repository.

## Index: `dracarys.json` at the root

```json
{
  "automations": {
    "extract-orders": "automations/extract-orders/dracarys.json",
    "extract-orders-audit": "automations/extract-orders-audit/dracarys.json"
  },
  "profiles": {
    "linux-dotnet8-x64": "profiles/linux-dotnet8-x64.json"
  }
}
```

The index has exactly these two fields:

| Field | Type | Meaning |
|---|---|---|
| `automations` | object | Each key is an automation id, matching `^[a-z0-9][a-z0-9-]*$`, and its value is the path of the automation's manifest. The path is relative to the root of the monorepo, with `/` as separator, inside it, and ends in `/dracarys.json`. The folder of the manifest is the automation folder, which may be anywhere in the monorepo. |
| `profiles` | object | Each key is a profile id, matching `^[A-Za-z0-9][A-Za-z0-9._-]*$`, and its value is the path of the profile file: relative to the root, with `/` as separator, inside the monorepo, ending in `.json`. |

- Only what the index lists enters Drogon's catalog. A manifest or a profile
  that the index does not list is ignored.
- A commit without the index, or whose index is not a JSON object with these
  two objects, has no catalog: Drogon keeps the catalog of the previous commit
  and logs the problem. Until a commit with a valid index arrives, the API
  answers `503 CATALOG_UNAVAILABLE`.
- An entry with an invalid id or path, a listed file that the commit does not
  have, or a rejected manifest or profile leaves out only that automation or
  that profile.

## Manifest: `automations/<id>/dracarys.json`

The manifest is the file that the index lists for the automation; in this test
monorepo, `automations/<id>/dracarys.json`.

```json
{
  "id": "extract-orders",
  "kind": "console",
  "profile": "linux-dotnet8-x64",
  "project": "extract-orders.csproj",
  "arguments": ["--dracarys-parameters", "{parameters}", "--dracarys-result", "{result}"],
  "result": "file"
}
```

The manifest has exactly these six fields:

| Field | Type | Meaning |
|---|---|---|
| `id` | string | Automation identifier, the `automation_id` of the API. It is equal to the key of the automation in the index. |
| `kind` | `console` or `winforms` | `console`: a process without a user interface. `winforms`: a Windows Forms automation, which needs a desktop session. |
| `profile` | string | Identifier of the execution profile: a key of `profiles` in the index. |
| `project` | string | Path of the project that Drogon builds, relative to the automation folder (the folder of the manifest), with `/` as separator, inside that folder. |
| `arguments` | array of strings | Arguments passed after the program. `{parameters}` and `{result}` are replaced by the paths of the parameters file and of the result file. Every other item is passed as is. |
| `result` | `file` | How the result comes back. `file`: the automation writes the result file described below. No other value is defined. |

Drogon rejects a manifest with a missing field, an unknown field or a value
outside this table.

## Profile: `profiles/<profile>.json`

The profile is the file that the index lists for it; in this test monorepo,
`profiles/<profile>.json`.

```json
{
  "os": "linux",
  "os_version": "any",
  "architecture": "x64",
  "runtime": "Microsoft.NETCore.App 8.0",
  "sdk": "8.0.100",
  "build_tool": "dotnet",
  "requires_desktop": false,
  "dependencies": []
}
```

The profile identifier is its key in the index, not the file name. The
profile has exactly these eight fields:

| Field | Type | Meaning |
|---|---|---|
| `os` | `linux` or `windows` | Operating system of the instance. |
| `os_version` | string | Homologated operating system version. `any` sets no constraint. The minimum Windows versions are still open in `doc/solucao.md`, so the test profiles use `any`. |
| `architecture` | `x64`, `x86` or `arm64` | Process architecture. |
| `runtime` | string | Runtime required by the automation: the framework name and its `major.minor` version. `Microsoft.NETCore.App 8.0` is met by any installed `Microsoft.NETCore.App 8.0.*`, as listed by `dotnet --list-runtimes`. `.NETFramework 4.8` names the .NET Framework 4.8 of Windows. |
| `sdk` | string | Minimum version of the .NET SDK that builds the project, as listed by `dotnet --list-sdks`. A newer SDK also builds it. |
| `build_tool` | `dotnet` or `msbuild` | Tool that builds the project. |
| `requires_desktop` | boolean | `true` when the automation needs an interactive desktop session (Windows Forms). |
| `dependencies` | array of strings | Local dependencies that must be installed on the instance, besides the runtime. Empty when there are none. |

## Execution

Drogon builds the project once per command, outside the attempt timeout, and
runs the program with the arguments of the manifest. For the reference
automations:

```sh
dotnet <automation>.dll --dracarys-parameters <parameters.json> --dracarys-result <result.json>
```

- **Parameters file.** A JSON object with the parameters of the command, as
  received by `POST /v1/executions` in `parameters`. It is `{}` when the command
  has no parameters.
- **Result file.** The automation writes a JSON object:

  | Field | Presence | Meaning |
  |---|---|---|
  | `summary` | always | Short sentence for the operator. |
  | `data` | on success | Structured result of the automation. |
  | `failure` | on failure | `{ "code": "<CODE>", "message": "<text>" }`, with a stable code in upper snake case. |

  ```json
  {
    "summary": "Extracted 2 orders for 2026-12-03.",
    "data": { "order_ids": ["P-1001", "P-1002"], "total_orders": 2, "total_amount_cents": 20000 }
  }
  ```

  ```json
  {
    "summary": "The orders table was not found.",
    "failure": { "code": "ELEMENT_NOT_FOUND", "message": "The orders selector does not exist in the current layout." }
  }
  ```

- **Exit code.** `0` on success, and only on success. Any other code is a
  failure, described by `failure` in the result file. Drogon records the exit
  code with the result.
- **Time.** Drogon ends the process when the attempt timeout expires. The
  automation does not need its own limit for the whole run.
- **Environment.** The automation does not receive Drogon's credentials. It
  reads its own configuration from the environment of the instance.
- **Output.** The standard output and error are kept for diagnosis, limited to
  a final excerpt. They never carry credentials.

## Reference automations

The three reference automations read the orders table of the fake target
application (`fake-target-app`) and implement the fixture **Extrair pedidos** of
`doc/fixtures-de-teste.md`: they read `reference_date` (`YYYY-MM-DD`), select
the rows of that date, sort them by `order_id` and sum `amount_cents`.

| Automation | Kind | Profile | Reads |
|---|---|---|---|
| `extract-orders` | `console` | `linux-dotnet8-x64` | The HTML table of `GET <DRACARYS_TARGET_URL>/orders?date=<reference_date>`. |
| `extract-orders-audit` | `console` | `linux-dotnet8-x64` | The same table, with the same logic. |
| `extract-orders-winforms` | `winforms` | `windows-dotnet-framework-48-x86` | The `DataGridView` of the Windows Forms test screen, the top-level window titled `Orders`, through UI Automation. It runs only on Windows and is homologated in Phase 11. |

`Selectors.IsOrdersGrid(id)` chooses the table by its `id`, or the grid by its
Windows Forms `Name` (the UI Automation `AutomationId`). Version **A** accepts
only `orders`; version **B** also accepts `orders-v2`. Without the `Orders`
window, `extract-orders-winforms` fails with `APPLICATION_UNAVAILABLE`.

Configuration of the Console reference automations:

| Variable | Required | Meaning |
|---|---|---|
| `DRACARYS_TARGET_URL` | yes | Absolute `http` or `https` URL of the target application. |
| `DRACARYS_TARGET_TIMEOUT_SECONDS` | no | Positive integer: how long to wait for the application. Default `100`. |

Failure codes and exit codes of the reference automations:

| Code | Exit | When |
|---|---|---|
| `INVALID_PARAMETERS` | 1 | The parameters file is missing, is not a JSON object or has no valid `reference_date`. |
| `INVALID_CONFIGURATION` | 1 | `DRACARYS_TARGET_URL` or `DRACARYS_TARGET_TIMEOUT_SECONDS` is missing or malformed. |
| `UNEXPECTED_ERROR` | 1 | Any other error, such as a malformed row in the table. |
| `ELEMENT_NOT_FOUND` | 2 | No table (or grid) is accepted by `Selectors.IsOrdersGrid`. |
| `APPLICATION_UNAVAILABLE` | 3 | The application cannot be reached or answers with an HTTP status other than 2xx, such as 503. |
| `TARGET_TIMEOUT` | 4 | The application does not answer within `DRACARYS_TARGET_TIMEOUT_SECONDS`. |

Without `--dracarys-result`, an automation cannot report a result: it writes
the problem to the standard error and exits with `1`.

## Self-contained projects

Each automation folder builds on its own, as Drogon materializes only the
index, the automation folder and the listed profiles of a commit:

- The project imports nothing from the folders above it:
  `ImportDirectoryBuildProps`, `ImportDirectoryBuildTargets` and
  `ImportDirectoryPackagesProps` are `false`.
- The reference automations have no NuGet package references.
- The `net8.0` automations turn off the end-of-life check of the target
  framework (`CheckEolTargetFramework`): .NET 8 is out of support since
  2026-11-10 and is kept only for the test profiles.
