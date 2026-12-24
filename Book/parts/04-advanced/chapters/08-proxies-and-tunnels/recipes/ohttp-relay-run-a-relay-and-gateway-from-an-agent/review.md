<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-run-a-relay-and-gateway-from-an-agent

Verdict: writer's check only

Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows, by the writer. Linux and macOS were not run. An independent review is owed.

- `who-saw-what` has a positive control (`message/ohttp-req` is found), since a sealed chunk comes in Base64 and a search without decoding finds nothing.
