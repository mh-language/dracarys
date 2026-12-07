# Gendry

Prepares fixes of failed automations with AI, for human review (Phase 08). Variables: [`../VARIABLES.md`](../VARIABLES.md#gendry).

## Entry points

| File | Run by | Command |
|---|---|---|
| `validate.mh` | the `validate-gendry` service, before the agent | `mhl run gendry/validate.mh --env-file <empty file>` |

## Other files at the root

| File | Content |
|---|---|
| `schema.sql` | Gendry's SQLite schema |

## tests/

`mhl test gendry/tests`, from `src/agents`: `validate.mh` and the schema.
