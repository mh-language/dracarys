<!-- Repository: mh-language/mhl-core-runtime · Template: Feature request -->
# Document the log redaction rule and allow marking a value as secret explicitly

**Is your feature request related to a problem? Please describe.**
Values read by `env("NAME")` are redacted from later output only when the variable name looks like a credential. The rule lives in `src/mhl-runtime/internal/features/auth/resolver.go` (`LooksSecretName`, `plausibleSecret`) and has three conditions:
- the name contains `TOKEN`, `SECRET`, `PASSWORD`, `PASSWD`, `PASSPHRASE` or `CREDENTIAL`, or `KEY` together with `API`, `ACCESS`, `PRIVATE`, `SECRET`, `CLIENT`, `ENCRYPT` or `SIGNING`;
- the value has at least 6 characters and is not a number or `true`/`false`/`yes`/`no`/`null`/`none`;
- the value is read with `env("NAME")`, without a default.

The `mhl-tools` skill only mentions redaction for `env()` inside agent `command`/`args` and extension properties. We first tested with short values, wrongly concluded that `*_API_KEY` was not redacted, and only found the real rule in the source.

There is also no way to mark a credential whose name falls outside the pattern:
- names in other languages, such as `SENHA` or `CHAVE`;
- `*_PAT`, `*_AUTH` or `*_PASS`;
- names imposed by a third party.

Tested with mhl 3.0.0 (darwin-arm64):
```mh
workflow Redact {
    step Read {
        const values = [env("X_TOKEN"), env("X_API_KEY"), env("X_PAT"), env("X_AUTH"), env("SHORT_TOKEN")]
        log("read: ${values.size()}")
    }

    step After {
        log("after: value-token-1 value-api-key-2 value-pat-3 value-auth-4 short")
    }
}
```
```sh
env -i PATH="$PATH" HOME="$HOME" X_TOKEN=value-token-1 X_API_KEY=value-api-key-2 X_PAT=value-pat-3 \
    X_AUTH=value-auth-4 SHORT_TOKEN=short mhl run redact.mh --env-file /dev/null
```
It prints `after: [REDACTED] [REDACTED] value-pat-3 value-auth-4 short`.

**Describe the solution you'd like**
1. Document the automatic rule in the stdlib reference and in the `mhl-tools` skill: the name words, the `KEY` qualifiers, the minimum length, the ignored values and the effect of a default in `env()`.
2. Add an explicit way to mark a secret, whatever the variable name. Some options:
   - `secret("NAME")`, which reads from the environment and registers the value for redaction;
   - `env("NAME", sensitive: true)`;
   - a list of name patterns in `mhlproj.json` or in `MHL_SECRET_NAMES`.

**Describe alternatives you've considered**
A naming convention: our own credentials end in `_TOKEN` and are read without a default. It does not help with names we do not control.

**Acceptance criteria**
1. The documentation describes the automatic rule, with one redacted and one non-redacted example.
2. A value read through the explicit form is shown as `[REDACTED]` in all later output and is not stored in clear in the checkpoint, whatever the variable name.
3. The explicit form also redacts values shorter than 6 characters, because the author declared them secret.
4. Programs that do not use the explicit form keep the current automatic behaviour.
