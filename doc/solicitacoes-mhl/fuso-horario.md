# Solicitação: conversão de fuso horário em `time.*`

**Versão testada.** MHL 3.0.0 (`mhl version`), em macOS 26.6.2 arm64 e no contêiner `debian:bookworm-slim` arm64. Investigação: [F00-T14](../investigacao-mhl-3.md#f00-t14--fuso-horário).

**Impacto no projeto.** O agendador do Drogon dispara automações em horários diários `HH:MM` de um fuso IANA configurado por automação, por exemplo `08:00` em `America/Sao_Paulo`. Sem conversão de fuso no MHL, o `comum/relogio.mh` chama um processo externo para obter a hora local: `date` com `TZ` no Linux e `pwsh` 7 no Windows. Isso acrescenta uma dependência por sistema operacional, e o `date` aceita um fuso inexistente sem erro, devolvendo a hora UTC. A validação do fuso também depende do sistema (`/usr/share/zoneinfo` ou a exceção do `pwsh`).

**Passos para reproduzir.**
```mh
workflow Fuso {
    step Converter {
        log(time.format("2026-12-03T13:00:00Z", "HH:mm"))
        log(time.parse("2026-12-03T10:00:00-03:00"))
    }
}
```
```sh
TZ=America/Sao_Paulo mhl run fuso.mh --env-file /dev/null
```

**Comportamento observado.** Imprime `13:00` e `2026-12-03T13:00:00Z`. O `time.*` trabalha só em UTC, ignora `TZ` e não oferece função ou parâmetro de fuso. O layout `"2006-01-02 15:04 MST"` sai como `2026-12-03 13:00 12ST`, porque o token `M` dos layouts do MHL é aplicado dentro de `MST`.

**Comportamento esperado.** Uma forma de converter um instante para a hora local de um fuso IANA, com erro para fuso inexistente, que funcione igual no Linux, no macOS e no Windows. Por exemplo, `time.in_zone(instante, "America/Sao_Paulo")` devolvendo `2026-12-03T10:00:00-03:00`, ou `time.format(instante, layout, zone: "America/Sao_Paulo")`. O runtime em Go pode embutir a base de fusos (`time/tzdata`) para não depender do sistema.

**Critérios de aceite.**
1. `time.format("2026-12-03T13:00:00Z", "HH:mm", zone: "America/Sao_Paulo")`, ou a forma equivalente adotada, devolve `10:00` no Linux, no macOS e no Windows.
2. `America/New_York` devolve `08:00` para `2026-12-03T13:00:00Z` e `09:00` para `2026-07-03T13:00:00Z` (horário de verão).
3. Um fuso inexistente, como `America/Nao_Existe`, lança um erro que cita o nome do fuso.
4. O resultado não depende de `tzdata` instalado no sistema nem da variável `TZ`.
