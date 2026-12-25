<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-compressed-batches-in-csharp
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only, after the fixes below: 6 cases pass.
## Findings
1. Fixed: the consumer had no time limit, so a consumer that hangs would have hung the program. It now has CurlClientOptions.Timeout, explained in the Discussion.
2. SurlServerOptions has no property for --kafka-fetch-compression; AdditionalArguments is the way, as the Discussion says.
