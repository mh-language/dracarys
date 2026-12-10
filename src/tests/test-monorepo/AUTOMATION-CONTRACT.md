# Automation contract

The files that describe the automations of the monorepo. The Three-Eyed Raven
of Dracarys reads the projects of each pending automation, classifies it and
proposes these files in a pull request, and a person of the team decides the
merge. The names below are contract names. Their Portuguese counterparts are
listed in `doc/glossario.md` of the Dracarys repository.

## Layout

```text
dracarys.json                      index, created by the Raven when missing
profiles/<profile>.json            one file per profile
automation/<id>/                   the folder of an automation
automation/<id>/dracarys.json      the manifest of the automation: its classification
automation/<id>/**/*.csproj        the projects of the automation
```

- **Automation.** Each direct child folder of `automation/` is an automation,
  and the name of the folder is its `id`. The `id` matches
  `^[A-Za-z0-9][A-Za-z0-9._-]*$`.
- **Classified.** An automation is classified when its folder has
  `dracarys.json`. The Raven never changes a manifest that already exists.
- **Pending.** An automation without `dracarys.json` is pending, and the Raven
  tries to classify it on every cycle.

## Files

The three files are JSON objects with exactly the fields below. A file with a
missing field, an unknown field or a value outside its table does not follow
the contract. The Raven writes them with two-space indentation, the fields in
the order of the tables and a final line break.

## Index: `dracarys.json` at the root

```json
{
  "automations": {
    "legacy-console": "automation/legacy-console/dracarys.json",
    "sdk-console": "automation/sdk-console/dracarys.json"
  },
  "profiles": {
    "linux-net8.0-x64-dotnet": "profiles/linux-net8.0-x64-dotnet.json",
    "windows-net48-x86-msbuild": "profiles/windows-net48-x86-msbuild.json"
  }
}
```

| Field | Type | Meaning |
|---|---|---|
| `automations` | object | Maps each automation `id` to the path of its manifest, `automation/<id>/dracarys.json`. |
| `profiles` | object | Maps each profile id to the path of its file, `profiles/<profile>.json`. A profile id matches `^[A-Za-z0-9][A-Za-z0-9._-]*$`. |

- The paths are relative to the root of the monorepo, with `/` as separator.
- The keys of both objects are in alphabetical order, by code point.
- The Raven adds entries and keeps the ones that exist.
- Without an index, the Raven creates one.
- With an index that is not a JSON object with exactly `automations` and
  `profiles`, both objects, the Raven generates no file in the cycle
  (`INVALID_INDEX`).
- An entry of `automations` that already exists for the `id` with another
  path leaves only that automation out (`INDEX_CONFLICT`).

## Manifest: `automation/<id>/dracarys.json`

```json
{
  "id": "legacy-console",
  "kind": "console",
  "profile": "windows-net48-x86-msbuild",
  "project": "LegacyConsole.csproj"
}
```

| Field | Type | Meaning |
|---|---|---|
| `id` | string | The name of the automation folder. |
| `kind` | `console` or `winforms` | `console`: a process without a user interface. `winforms`: a Windows Forms application. |
| `profile` | string | The id of the profile: a key of `profiles` in the index. |
| `project` | string | The path of the executable project, a `.csproj`, relative to the automation folder, with `/` as separator, inside that folder. |

## Profile: `profiles/<profile>.json`

```json
{
  "os": "windows",
  "architecture": "x86",
  "runtime": ".NETFramework 4.8",
  "build_tool": "msbuild",
  "requires_desktop": false
}
```

| Field | Type | Meaning |
|---|---|---|
| `os` | `windows` or `linux` | The operating system. |
| `architecture` | `x86`, `x64` or `arm64` | The process architecture. |
| `runtime` | string | The framework and its version: `.NETFramework X.Y` or `.NETFramework X.Y.Z`, `Microsoft.NETCore.App X.Y` or `Microsoft.WindowsDesktop.App X.Y`, such as `.NETFramework 4.7.2` or `Microsoft.NETCore.App 8.0`. |
| `build_tool` | `msbuild` or `dotnet` | The tool that builds the project. |
| `requires_desktop` | boolean | `true` for Windows Forms, which needs a desktop session. |

The profile id is its key in the index. The Raven names the profiles it
generates `<os>-<framework>-<architecture>-<build_tool>`, with `-desktop` at
the end when `requires_desktop` is `true`, and the framework in its short form:
`net48`, `net472`, `netcoreapp3.1` or `net8.0`. For example,
`windows-net48-x86-msbuild-desktop` and `linux-net8.0-x64-dotnet`. A profile
that the index already lists is reused as it is.
