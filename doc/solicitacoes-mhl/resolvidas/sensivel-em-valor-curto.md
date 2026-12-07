# Solicitação: `sensitive: true` em valor vazio ou curto não deve desfigurar a saída

**Situação.** Resolvida no MHL 3.2.0 (2026-12-07). Um valor em branco não entra mais no mascaramento, e um valor longo continua mascarado. Para um valor curto, o runtime ainda troca toda ocorrência do texto; o critério 2 foi atendido pela documentação dessa regra na skill `mhl-tools`. Os critérios 1 a 3 foram verificados. O projeto adotou o 3.2.0 em 2026-12-07, e o `Config.env_value` deixou de reler a variável. [Verificação](../../investigacao-mhl-3.md#verificação-do-mhl-320-e-do-mhla2a-110). Aberta em 2026-12-06.

**Versão testada.** MHL 3.1.0 (`mhl version`), em macOS 26.6.2 arm64. Investigação: [verificação do MHL 3.1.0](../../investigacao-mhl-3.md#verificação-do-mhl-310-e-do-mhldatasqlite-101).

**Impacto no projeto.** O Dracarys lê toda credencial com `env(nome, sensitive: true)`. A validação da partida lê cada variável e informa as ausentes. Quando uma credencial está definida só com espaços, por erro de configuração, o valor `" "` passa a ser mascarado, e todo espaço da saída seguinte vira `[REDACTED]`, inclusive na mensagem que explica o erro. Com um valor de um caractere, como `a`, toda letra `a` da saída é trocada. Não há vazamento, mas a mensagem de erro fica ilegível justamente quando a configuração está errada.

**Passos para reproduzir.**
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

**Comportamento observado.**
```text
X_TOKEN=" ":  value[REDACTED]size:[REDACTED]1
              Validate[REDACTED]a[REDACTED]step:[REDACTED]after
X_TOKEN="a":  v[REDACTED]lue size: 1
```
O mesmo acontece com a mensagem de erro de um step que falha depois da leitura: `mhl: runtime:[REDACTED]step[REDACTED]"Validate"[REDACTED]failed:…`.

**Comportamento esperado.** Um valor vazio ou só com espaços não é segredo e não entra no mascaramento, mesmo com `sensitive: true`. Para valores curtos, a documentação diz o efeito de marcar um valor de poucos caracteres, ou o runtime só mascara ocorrências inteiras do valor, delimitadas por caracteres que não sejam letra ou dígito.

**Critérios de aceite.**
1. Com `X_TOKEN=" "` ou `X_TOKEN=""`, `env("X_TOKEN", sensitive: true)` não muda nenhuma saída seguinte.
2. Com `X_TOKEN="a"`, a palavra `Validate` sai inteira na saída seguinte, ou a skill `mhl-tools` documenta que um valor curto marcado como segredo é trocado onde aparecer.
3. Um valor de 6 ou mais caracteres continua mascarado como hoje, em toda saída e no checkpoint.
