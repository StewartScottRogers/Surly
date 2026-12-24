<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# client-hints facts
Checked against: surl 0.4.0-preview.32, curl 0.4.0-preview.31, 2026-12-24, windows.

- curl ignores `Accept-CH` and `Critical-CH`, over http and https, in one run or the next: `--client-hints` sends its three hints and no more. Send others with -H.
- surl `--accept-ch`, `--critical-ch`, `--vary`: pattern=... ; with no rule matching, the path's own file is served, so `/` is 404 when it has none. A rule naming a missing file is 404, found only on request.
- `Vary` names every matching rule's field and each critical hint; it is not on a 404. A `--critical-ch` hint needs an `--accept-ch` with the same pattern; `Authorization` is refused in `--vary` (both exit 2).
- Event `client_hint_rule_applied` for each request to a path with rules: `rule_number` (0 for none), `field`, `value`, `file`. In Surl.Api set `RecordExchanges` and use `WaitForEventAsync` with `AfterSequence`.

## Recipes
client-hints-ask-a-client-for-hints, client-hints-send-user-agent-client-hints and their twins.
