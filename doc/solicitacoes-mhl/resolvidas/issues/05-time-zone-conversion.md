<!-- Repository: mh-language/mhl-core-runtime · Template: Feature request -->
# Time zone conversion in `time.*`

**Is your feature request related to a problem? Please describe.**
`time.*` works only in UTC. It ignores `TZ` and offers no function or parameter to convert an instant to the local time of an IANA zone. Tested with mhl 3.0.0 on darwin-arm64 and in a `debian:bookworm-slim` arm64 container:
```mh
workflow Zone {
    step Convert {
        log(time.format("2026-12-03T13:00:00Z", "HH:mm"))
        log(time.parse("2026-12-03T10:00:00-03:00"))
    }
}
```
`TZ=America/Sao_Paulo mhl run tz.mh --env-file /dev/null` prints `13:00` and `2026-12-03T13:00:00Z`.

We run daily jobs at a local `HH:MM` in a configured zone, and we key scheduled runs by local date and minute. Today we call an external process to get the local time: `date` with `TZ` on Linux and macOS, and PowerShell 7 (`TimeZoneInfo`) on Windows. This adds one dependency per OS. `date` also accepts a non-existent zone without an error and silently returns UTC, so we have to validate the zone separately against `/usr/share/zoneinfo` or the PowerShell exception.

**Describe the solution you'd like**
A way to convert an instant to the local time of an IANA zone that fails on an unknown zone and works the same on Linux, macOS and Windows. For example:
- `time.in_zone(instant, "America/Sao_Paulo")` returning `2026-12-03T10:00:00-03:00`;
- `time.format(instant, layout, zone: "America/Sao_Paulo")`.

The Go runtime could embed the zone database (`time/tzdata`), so the result does not depend on the host.

**Describe alternatives you've considered**
The `date` and PowerShell calls described above, with our own zone validation.

**Additional context**
While testing we also saw that the layout `"2006-01-02 15:04 MST"` renders as `2026-12-03 13:00 12ST`: the `M` token of mhl layouts is applied inside `MST`.

**Acceptance criteria**
1. `time.format("2026-12-03T13:00:00Z", "HH:mm", zone: "America/Sao_Paulo")`, or the equivalent form adopted, returns `10:00` on Linux, macOS and Windows.
2. `America/New_York` gives `08:00` for `2026-12-03T13:00:00Z` and `09:00` for `2026-07-03T13:00:00Z` (daylight saving time).
3. An unknown zone such as `America/Nao_Existe` throws an error that names the zone.
4. The result depends neither on the host's tzdata nor on `TZ`.
