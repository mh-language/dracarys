<!-- Repository: mh-language/mhl-core-runtime · Template: Bug report -->
# `env(name, sensitive: true)` on a blank or one-character value masks every occurrence in later output

**Describe the bug**
`env("X_TOKEN", sensitive: true)` adds the value to the redaction set whatever its length. When the variable is set to a blank value by mistake, every space in later output becomes `[REDACTED]`, including the error message that explains the misconfiguration. A one-character value masks that character everywhere.

**To Reproduce**
```mh
/// Blank or short value marked sensitive.
workflow Blank {
    step S {
        var v = env("X_TOKEN", sensitive: true)
        log("value size: ${v.size()}")
        log("Validate a step: after")
    }
}
```
```sh
env -i PATH="$PATH" HOME="$HOME" X_TOKEN=" " mhl run blank.mh --env-file /dev/null
env -i PATH="$PATH" HOME="$HOME" X_TOKEN="a" mhl run blank.mh --env-file /dev/null
```

**Observed**
```text
X_TOKEN=" ":  value[REDACTED]size:[REDACTED]1
              Validate[REDACTED]a[REDACTED]step:[REDACTED]after
X_TOKEN="a":  v[REDACTED]lue size: 1
```
A step that fails afterwards prints `mhl: runtime:[REDACTED]step[REDACTED]"Validate"[REDACTED]failed:…`.

**Expected behavior**
- An empty or whitespace-only value is never added to the redaction set, even with `sensitive: true`.
- For very short values, either redact only whole occurrences (bounded by non-alphanumeric characters), or document in the `mhl-tools` skill that a short value marked sensitive is replaced wherever it appears.
- Values of 6 or more characters keep today's behaviour, in output and in checkpoints.

**Environment**
- mhl 3.1.0, macOS arm64.

**Workaround**
Read the variable without `sensitive:` first and re-read it with `sensitive: true` only when it is not blank.
