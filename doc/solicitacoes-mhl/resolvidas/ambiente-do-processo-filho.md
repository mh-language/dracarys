# Solicitação: controle do ambiente de `cmd.exec`, `cmd.exec_all` e `agent`

**Situação.** Resolvida no MHL 3.1.0 (2026-12-06): `env:`, `env_remove:` e `env_clear:` em `cmd.exec`, `cmd.exec_all` e agentes `cli/*`. Os critérios 1 a 3 foram verificados no macOS; o 4 (Windows) fica para a Fase 11. [Verificação](../../investigacao-mhl-3.md#verificação-do-mhl-310-e-do-mhldatasqlite-101).

**Versão testada.** MHL 3.0.0, em macOS 26.6.2 arm64. Investigação: [F00-T05](../../investigacao-mhl-3.md#f00-t05--cmdexec-com-timeout-vindo-de-env) e [F00-T13](../../investigacao-mhl-3.md#f00-t13--agentes-de-ia).

**Impacto no projeto.** A especificação do Dracarys exige que cada integração receba somente as credenciais que usa. Os agentes iniciam automações .NET, compilam e testam código gerado por IA e chamam CLIs de IA. Como todo processo filho herda o ambiente inteiro do `mhl`, inclusive o que veio do `--env-file`, uma automação ou um build veria o token do GitHub do agente. Um contorno possível seria pôr `env -u <NOME> …` à frente de cada argv no Linux, mas no Windows não há `env`, e a forma equivalente depende de um shell. O projeto aceitou a herança como risco até o MHL oferecer controle de ambiente.

**Passos para reproduzir.**
```mh
workflow Heranca {
    step S {
        const r = cmd.exec(["sh", "-c", "echo [$SEGREDO]"], timeout: 5s)
        log(r.stdout)
    }
}
```
```sh
printf 'SEGREDO=valor\n' > agente.env
env -i PATH="$PATH" HOME="$HOME" mhl run heranca.mh --env-file agente.env
```

**Comportamento observado.** Imprime `[valor]`. O `cmd.exec(command, timeout?, encoding?, cwd?)` e o `agent` (`command`, `args`, `cwd`, `stdin`…) não têm parâmetro para limpar, remover ou definir variáveis do processo filho.

**Comportamento esperado.** Um parâmetro de ambiente em `cmd.exec`, `cmd.exec_all` e na declaração de `agent`, por exemplo `env: {"DOTNET_CLI_HOME": "/tmp"}`, `env_remove: ["GITHUB_TOKEN"]` e `env_clear: true`, que funcione igual no Linux, no macOS e no Windows. Os valores passados em `env:` não aparecem em logs, rastros nem checkpoints.

**Critérios de aceite.**
1. `cmd.exec(["sh","-c","echo [$SEGREDO]"], env_remove: ["SEGREDO"])` imprime `[]` com `SEGREDO` definido no processo `mhl` ou no `--env-file`.
2. `env_clear: true` com `env: {"A": "1"}` deixa no filho só `A` (mais o mínimo que o sistema exigir, documentado).
3. O mesmo vale para cada comando de `cmd.exec_all` e para um `agent` com `engine: "cli/…"`.
4. O comportamento é igual no Windows, sem depender de `env`, `cmd.exe` ou PowerShell.
