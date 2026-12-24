<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sigstore-verify-with-a-public-key
Verdict: written and checked by its author; an independent review is still to come.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only: 12 cases pass, twice in a row.
## Findings
1. Fixtures: a P-256 release key, a second key and a test log made for the recipe; private keys were not kept. The log entry has index 4, and the certificate bundle uses the older recipe's entry 1, so build/sigstore_log.py can sign all sigstore recipes again together.
2. Only ECDSA P-256 is checked; curl's help also names P-384, P-521, Ed25519 and RSA.
