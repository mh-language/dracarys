# Solicitação: resultado por comando quando um item do `cmd.exec_all` estoura o timeout

**Situação.** Resolvida no MHL 3.1.0 (2026-12-06): `on_timeout: "result"` em `cmd.exec` e `cmd.exec_all`. Os critérios 1 a 3 foram verificados no macOS; o 4 (Windows) fica para a Fase 11. O item que estoura é encerrado com SIGKILL, sem carência. [Verificação](../../investigacao-mhl-3.md#verificação-do-mhl-310-e-do-mhldatasqlite-101).

**Versão testada.** MHL 3.0.0, em macOS 26.6.2 arm64. Investigação: [F00-T06](../../investigacao-mhl-3.md#f00-t06--cmdexec_all).

**Impacto no projeto.** O Drogon executa até N automações em paralelo, em lotes, com `cmd.exec_all`, e cada uma tem um timeout de tentativa. Quando uma estoura, o `cmd.exec_all` inteiro lança, e os resultados das demais, inclusive as já concluídas, se perdem. Como `spawn` só aceita `<Agent>.run(...)`, não há outra forma de rodar comandos em paralelo com tratamento por item. O contorno é envolver cada automação com `timeout -k <carência> <limite>` (GNU coreutils), que transforma o estouro em saída 124. No Windows não há equivalente direto.

**Passos para reproduzir.**
```mh
workflow Lote {
    step S {
        const rs = cmd.exec_all([
            ["sh", "-c", "echo rapido"],
            ["sh", "-c", "sleep 5; echo lento"],
            ["sh", "-c", "exit 4"]
        ], timeout: 2s)
        log(rs)
    }
}
```

**Comportamento observado.** O step falha com `cmd.exec_all[1]: cmd.exec ["sh" "-c" "sleep 5; echo lento"]: tools: command "sh" cancelled: context deadline exceeded`. Os resultados de `echo rapido` e `exit 4` não ficam disponíveis.

**Comportamento esperado.** Uma opção que devolva o estouro como valor, por comando, por exemplo `cmd.exec_all(cmds, timeout: 2s, on_timeout: "value")`, com `{stdout, stderr, exit_code, timed_out: true}` no item que estourou e os resultados normais nos demais. Alternativamente, o mesmo campo `timed_out` em `cmd.exec`.

**Critérios de aceite.**
1. No exemplo, com a nova opção, o resultado tem três itens, na ordem de entrada: `rapido` com saída 0, o item lento com `timed_out: true`, e o terceiro com `exit_code` 4.
2. A árvore de processos do item que estourou é encerrada, como hoje.
3. Sem a opção, o comportamento atual se mantém.
4. O comportamento é igual no Windows.
