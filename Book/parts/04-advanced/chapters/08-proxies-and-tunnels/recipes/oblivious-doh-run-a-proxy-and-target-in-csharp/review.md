<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oblivious-doh-run-a-proxy-and-target-in-csharp

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. The cases had the default limit of 60 s, short for a first `dotnet` build on a busy machine. Fixed: `timeout: 120`.

Minor, left as it is:

- `VerifyPeer = false` is explained and tied to tests.
