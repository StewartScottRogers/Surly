<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sigstore-verify-with-a-public-key
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only, after the fixes below: 12 cases pass.
## Findings
1. public-log-by-default needs no network: curl carries the public log's keys (read in the source).
2. Open, small: no case shows the advice curl prints after exit 60. A stderr-contains in another-key cannot hold both lines; a case of its own could.
3. Only an ECDSA P-256 key is checked; curl's help names other kinds, and the recipe claims none of them.
4. Nothing changed.
