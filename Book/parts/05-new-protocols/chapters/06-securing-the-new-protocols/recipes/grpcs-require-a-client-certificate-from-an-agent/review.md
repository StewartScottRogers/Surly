<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpcs-require-a-client-certificate-from-an-agent
Verdict: written and checked by its author; an independent review is still to come.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only: 5 cases pass, twice in a row.
## Findings
1. The refusals are proved by exchange_ended with 0 bytes received, not by curl's exit code.
