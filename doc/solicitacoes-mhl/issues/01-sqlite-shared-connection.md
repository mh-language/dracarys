<!-- Repository: mh-language/mhl-core-runtime · Suggested label: bug -->
# `mhl.data.sqlite`: every `extension data` declaration shares the first connection, so writes silently go to the wrong database

**Version.** mhl 3.0.0 (darwin-arm64), `mhl.data.sqlite` 1.0.0 from `packages-v1.1.0` (sha256 `6ed87fc287cf5e975f715ad1f19d7f6c8a2d544c0d1fbef437781657401ff4cf`), loaded from a bundle through `MHL_BUNDLED_EXTENSIONS`.

**Summary.** The SQLite sidecar opens one connection per `mhl` process, with the `path` and `read_only` of the first call. It then reuses that connection for every `extension data` declaration, even one with a different `path`. Writes through the second declaration land in the first file without any error, and the second file is never created.

**Steps to reproduce.**
```mh
extension data First {
    path: env("DB_FIRST", "first.db")
    read_only: false
}

extension data Second {
    path: env("DB_SECOND", "second.db")
    read_only: false
}

workflow TwoDbs {
    step Write {
        First.execScript("CREATE TABLE IF NOT EXISTS t (origin TEXT)")
        First.exec("INSERT INTO t (origin) VALUES (?1)", "via-first")
        Second.execScript("CREATE TABLE IF NOT EXISTS t (origin TEXT)")
        Second.exec("INSERT INTO t (origin) VALUES (?1)", "via-second")
        log("First sees: ${json.stringify(First.query("SELECT origin FROM t"))}")
        log("Second sees: ${json.stringify(Second.query("SELECT origin FROM t"))}")
    }
}
```
```sh
DB_FIRST=$PWD/first.db DB_SECOND=$PWD/second.db mhl run two_dbs.mh --env-file /dev/null
ls *.db
```

**Observed.**
```text
First sees: [{"origin":"via-first"},{"origin":"via-second"}]
Second sees: [{"origin":"via-first"},{"origin":"via-second"}]
first.db
```
The same happens when the two declarations live in different files run by `mhl test <dir>`, which runs every file in one process. A `path` computed by an expression that changes between calls also stays pinned to its first value.

**Where it comes from.** `src/mhl-runtime/internal/extension/external/external.go` gives every instance of a package the same child process. `src/mhl-packages/mhl.data.sqlite/src/main.rs` (`Server::config`) reads the properties only on the first call. The registry already tells declarations apart (`declKey` in `internal/extension/registry.go`).

**Expected.** Each declaration, identified by its name and resolved properties as `declKey` already does, gets its own connection, opened at its own `path` and with its own `read_only`.

**Impact.** Our application runs several agent processes, each owning one SQLite file. In production every process opens one database, so it works. But any process that touches two databases writes to the wrong file without an error. That covers a test run over several agents and an installation health check. As a workaround we keep a single declaration, pick the database once per process, and fail on any attempt to switch.

**Acceptance criteria.**
1. In the example, `First` holds 1 row and `Second` holds 1 row, each in its own file.
2. Two declarations on the same `path`, one `read_only: true` and one `false`, each keep their mode: the read-only one still refuses writes.
3. A `path` that changes between calls either opens the new file or fails with a clear message. It never writes to the previous file.
4. `busy_timeout_ms` and the other properties apply per declaration.
5. If one connection per process is an intended design, a second declaration with a different `path` fails with a clear error instead of writing to the first file.
