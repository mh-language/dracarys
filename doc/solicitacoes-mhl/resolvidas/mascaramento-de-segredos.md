# Solicitação: regra de mascaramento documentada e marcação explícita de segredos

**Situação.** Resolvida no MHL 3.1.0 (2026-12-06): `env(nome, sensitive: true)` e a regra automática documentada na skill `mhl-tools`. Os critérios 1 a 4 foram verificados. [Verificação](../../investigacao-mhl-3.md#verificação-do-mhl-310-e-do-mhldatasqlite-101).

**Versão testada.** MHL 3.0.0, em macOS 26.6.2 arm64. Investigação: [achado lateral da Fase 00](../../investigacao-mhl-3.md#achado-lateral--mascaramento-de-segredos-no-log), corrigido em 2026-12-06.

**Impacto no projeto.** O Dracarys usa o mascaramento do log como rede de segurança para credenciais. A regra que decide o que é mascarado só existe no fonte (`internal/features/auth/resolver.go`, funções `LooksSecretName` e `plausibleSecret`). A skill `mhl-tools` só cita o mascaramento de `env()` em `command`/`args` de agentes e em propriedades de extensão. A regra tem três condições:
- **Nome da variável:** contém `TOKEN`, `SECRET`, `PASSWORD`, `PASSWD`, `PASSPHRASE` ou `CREDENTIAL`, ou contém `KEY` junto de `API`, `ACCESS`, `PRIVATE`, `SECRET`, `CLIENT`, `ENCRYPT` ou `SIGNING`.
- **Valor:** tem 6 ou mais caracteres e não é número nem `true`, `false`, `yes`, `no`, `null` ou `none`.
- **Leitura:** por `env("NOME")`, sem padrão.

Sem essa documentação, a primeira sonda do projeto usou valores curtos e concluiu, errado, que `*_API_KEY` não era mascarado. Também não há como marcar como segredo uma variável fora do padrão:
- um nome em outro idioma (`SENHA`, `CHAVE`);
- `*_PAT`, `*_AUTH` ou `*_PASS`;
- um nome fixado por terceiros.

Uma credencial lida com `env("NOME", "padrao")` também perde o mascaramento. O projeto contorna com uma regra de nome: as credenciais próprias terminam em `_TOKEN` e são lidas sem padrão.

**Passos para reproduzir.**
```mh
workflow Mascara {
    step Ler {
        const lidos = [env("X_TOKEN"), env("X_API_KEY"), env("X_SENHA"), env("X_PAT"), env("CURTO_TOKEN")]
        log("lidos: ${lidos.size()}")
    }

    step Depois {
        log("depois: valor-token-1 valor-api-key-2 valor-senha-3 valor-pat-4 curto")
    }
}
```
```sh
env -i PATH="$PATH" HOME="$HOME" X_TOKEN=valor-token-1 X_API_KEY=valor-api-key-2 X_SENHA=valor-senha-3 \
    X_PAT=valor-pat-4 CURTO_TOKEN=curto mhl run mascara.mh --env-file /dev/null
```

**Comportamento observado.** Imprime `depois: [REDACTED] [REDACTED] valor-senha-3 valor-pat-4 curto`. As variáveis `X_SENHA` e `X_PAT` não são reconhecidas como segredo, e `CURTO_TOKEN` fica abaixo do mínimo de 6 caracteres. Nenhuma forma da linguagem permite declarar que esses valores são segredos.

**Comportamento esperado.**
1. A regra do mascaramento automático fica documentada na referência da stdlib e na skill `mhl-tools`: as palavras do nome, os qualificadores de `KEY`, o tamanho mínimo, os valores ignorados e o efeito do padrão em `env()`.
2. Uma forma explícita de marcar um segredo, qualquer que seja o nome da variável. Por exemplo:
   - `secret("NOME")`, que lê do ambiente e registra o valor para mascaramento;
   - `env("NOME", sensitive: true)`;
   - uma lista de padrões de nome no `mhlproj.json` ou em `MHL_SECRET_NAMES`.

**Critérios de aceite.**
1. A documentação descreve a regra automática com as condições acima e um exemplo de nome mascarado e de nome não mascarado.
2. Um valor lido pela forma explícita sai como `[REDACTED]` em toda saída seguinte e não vai em claro para o checkpoint, qualquer que seja o nome da variável.
3. A forma explícita mascara valores com menos de 6 caracteres, porque o autor declarou que são segredo.
4. Quem não usa a forma explícita mantém o comportamento automático atual.
