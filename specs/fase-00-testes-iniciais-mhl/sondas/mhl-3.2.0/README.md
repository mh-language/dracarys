# Sonda do MHL 3.2.0 e do `mhl.a2a` 1.1.0

Sustenta a baixa das solicitações [7](../../../../doc/solicitacoes-mhl/resolvidas/sensivel-em-valor-curto.md) e [8](../../../../doc/solicitacoes-mhl/resolvidas/cliente-a2a.md). As saídas e as conclusões estão na [verificação do MHL 3.2.0](../../../../doc/investigacao-mhl-3.md#verificação-do-mhl-320-e-do-mhla2a-110).

O ambiente da rodada de 2026-12-07:
- MHL 3.2.0 em macOS arm64, numa pasta de rascunho, fora do `~/.mhl/bin`;
- `mhl.a2a` 1.1.0, da release `packages-v1.2.0`. O 3.2.0 ainda lista a `packages-v1.1.1`, então o pacote entra pela URL e com `--allow-unofficial`. O lock está em `a2a/client/extensions.lock`.

## Como rodar

Nos comandos, `mhl` é o binário do 3.2.0.

**Solicitação 7, em `mask/`:**

```sh
for v in ' ' '' 'a'; do
  env -i PATH="$PATH" HOME="$HOME" X_TOKEN="$v" mhl run blank.mh --env-file /dev/null
done
env -i PATH="$PATH" HOME="$HOME" X_TOKEN=abcdef123 mhl run long.mh --env-file /dev/null
```

**Solicitação 8, em `a2a/`.** Use uma pasta de rascunho fora do repositório:

```sh
cp -R a2a /tmp/a2a-probe && cd /tmp/a2a-probe/client
mhl extension install \
  "https://github.com/mh-language/mhl-core-runtime/releases/download/packages-v1.2.0/mhl-a2a.tar.gz#sha256=052e0b8a73b6ef6b6ecea0ed9717cddedd5692c305d3dbccdf0a052ce761bcfe" \
  --allow-unofficial
export MHL_BUNDLED_EXTENSIONS=        # só o pacote da pasta

(cd ../server && MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18799 . &)
env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS= PROBE_URL=http://127.0.0.1:18799/ PROBE_TOKEN=probe-token-123456 \
  mhl run criteria.mh --env-file /dev/null

(cd ../server-wait && MHL_SERVE_TOKEN=probe-token-123456 mhl serve a2a --addr 127.0.0.1:18797 . &)
env -i PATH="$PATH" HOME="$HOME" MHL_BUNDLED_EXTENSIONS= PROBE_URL=http://127.0.0.1:18797/ PROBE_TOKEN=probe-token-123456 \
  mhl run plain.mh --env-file /dev/null
```

Os papéis dos programas:
- `criteria.mh` cobre os critérios 1 a 3 contra `server/`, que tem `Register`, uma skill com entradas obrigatórias, e `Wait`, que leva 3 s.
  - A declaração `Down` aponta para a porta 18798, onde nada escuta.
  - O último passo mostra que o `send` só com texto ainda exige `metadata.skill` quando o servidor tem mais de uma skill.
- `plain.mh` cobre o critério 4 contra `server-wait/`, que tem uma skill só.
