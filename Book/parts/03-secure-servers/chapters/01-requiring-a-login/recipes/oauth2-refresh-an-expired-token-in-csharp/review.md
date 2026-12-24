<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-refresh-an-expired-token-in-csharp
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31, 2026-12-24, Windows only, after any fixes below: 6 of 6 cases pass.
## Findings
1. The server's clock moves, so no case waits for a token to expire.
2. Fixed: added the missing link to the device recipe, which already linked here.
3. The redirect port is picked, released and then taken by curl. Another program could take it between; rare, and the option needs a number beforehand.
