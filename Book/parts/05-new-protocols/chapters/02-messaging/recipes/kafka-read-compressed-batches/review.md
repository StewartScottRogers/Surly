<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-compressed-batches
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only, after the fixes below: 11 cases pass.
## Findings
1. The trace files are safe to read as soon as curl ends: surl records the bytes before it sends them and flushes each write (read in the source).
2. Nothing changed. The marks depend on the six-letter topic name, which the Discussion says.
3. The producer side is not covered: curl does not compress.
