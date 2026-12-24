<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpcs-require-a-client-certificate-in-csharp
Verdict: written and checked by its author; an independent review is still to come.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only: 7 cases pass, twice in a row.
## Findings
1. The curl code of a refused handshake differs by platform, so the cases check the server's log line, seen on Windows only.
