<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: npipe-serve-on-a-named-pipe-in-csharp

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept.**

1. `Exchanges[0]` is read straight after the transfer. That is safe: the property first catches up with what the server has published.
2. Accepted: `no-port` picks a free port and releases it, so another program could take it in between; the chance is small.
3. `windows-only` was not run here. Its text and exit code agree with Surl's source.
