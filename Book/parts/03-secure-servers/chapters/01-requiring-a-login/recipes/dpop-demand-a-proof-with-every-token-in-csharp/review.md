<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dpop-demand-a-proof-with-every-token-in-csharp
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31, 2026-12-24, Windows only, after any fixes below: 6 of 6 cases pass.
## Findings
1. Fixed: the text did not say plainly that DpopRequired alone still serves a request with no token. It does now, and points to the console recipe, which has the case.
2. The clock case moves the server's clock ten minutes against a limit of five, so a slow runner does not matter.
3. CurlResponse.Headers is empty with the dpop option, a fault the writer reported; the program reads the reason from the server instead.
