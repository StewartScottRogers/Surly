<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-compressed-batches
Verdict: written and checked by its author; an independent review is still to come.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only: 11 cases pass, twice in a row.
## Findings
1. Compression is proved by each codec's first bytes in surl's --trace, not by the records arriving. The marks fall within one 16-byte trace line because the topic has six letters; the Discussion says so.
2. The producer side is not covered: curl does not compress.
