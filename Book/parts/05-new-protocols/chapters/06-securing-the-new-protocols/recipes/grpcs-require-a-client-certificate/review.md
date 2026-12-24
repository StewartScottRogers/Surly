<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpcs-require-a-client-certificate
Verdict: written and checked by its author; an independent review is still to come.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only: 11 of 12 cases pass, twice in a row.
## Findings
1. The certificate is a gate and not a login: --auth external does not reach gRPC, so the Solution needs --allow-anonymous beside --cacert (or an account). Both ways have cases.
2. pem-elsewhere runs only on Linux and macOS and has not been run.
3. The log wording for a refused certificate has been seen on Windows only.
