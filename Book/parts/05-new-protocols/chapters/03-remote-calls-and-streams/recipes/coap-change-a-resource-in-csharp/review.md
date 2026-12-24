<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-change-a-resource-in-csharp

The writer's own check. An independent review is still to come.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only.

- All 6 cases passed twice in a row in `verify.py`.
- `lint.py` had no findings.
- `build.py --only` was run and `.generated/solution.adoc` was read.
- Fault in Surl: StoreChangedEvent.ExchangeId is null for a CoAP PUT and set for the same PUT over HTTP. The recipe does not use the event.
- Linux and macOS have not been run.
