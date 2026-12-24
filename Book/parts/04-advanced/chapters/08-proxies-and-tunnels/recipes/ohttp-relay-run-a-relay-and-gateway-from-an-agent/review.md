<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-run-a-relay-and-gateway-from-an-agent

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. `502` was explained as a gateway that is gone. It is any gateway the relay cannot reach. Reworded.
2. The key is fetched from the gateway itself, which then sees the client's address. Added.
3. The cases had the default limit of 60 s, short for a first `dotnet` build on a busy machine. Fixed: `timeout: 120`.
