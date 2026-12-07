# Samwell Tarly

Ports legacy automations (.NET Framework of any version, or a .NET older than the target) to modern .NET on Linux and hands the migration to human review in a pull request opened by the Raven (Phase 09). Variables: [`../VARIABLES.md`](../VARIABLES.md#samwell-tarly).

## Entry points

| File | Run by | Command |
|---|---|---|
| `validate.mh` | the `validate-samwell` service, before the agent | `mhl run samwell/validate.mh --env-file <empty file>` |

## Other files at the root

| File | Content |
|---|---|
| `schema.sql` | Samwell's SQLite schema |

## tests/

`mhl test samwell/tests`, from `src/agents`: `validate.mh` and the schema.
