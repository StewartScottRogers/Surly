<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-run-a-relay-and-gateway-in-csharp

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. `who-saw-what` printed only `False`, so an empty record would have passed. It now first finds `message/ohttp-req` in the relay's record.
2. The key is fetched from the gateway itself, which then sees the client's address. Added.
3. The cases had the default limit of 60 s, short for a first `dotnet` build on a busy machine. Fixed: `timeout: 120`.
