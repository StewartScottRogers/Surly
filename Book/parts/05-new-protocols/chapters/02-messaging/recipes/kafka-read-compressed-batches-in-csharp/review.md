<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-compressed-batches-in-csharp
Verdict: written and checked by its author; an independent review is still to come.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only: 6 cases pass, twice in a row.
## Findings
1. SurlServerOptions has no property for --kafka-fetch-compression; the program uses AdditionalArguments and the Discussion says so.
2. The byte-count comparison uses long, repetitive records, so it does not depend on how well a platform's codec compresses.
