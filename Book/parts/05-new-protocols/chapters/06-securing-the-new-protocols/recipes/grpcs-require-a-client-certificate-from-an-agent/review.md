<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpcs-require-a-client-certificate-from-an-agent
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only, after the fixes below: 5 cases pass.
## Findings
1. Fixed: --max-time was used and not explained.
2. Fixed: the text named UNAUTHENTICATED, which no case here shows. It now points to the console recipe, which has the case.
3. The refusals are proved by 0 bytes received, not by curl's exit code.
