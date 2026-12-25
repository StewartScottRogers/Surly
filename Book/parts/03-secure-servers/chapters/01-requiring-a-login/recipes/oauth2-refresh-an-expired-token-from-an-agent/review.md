<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-refresh-an-expired-token-from-an-agent
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31, 2026-12-24, Windows only, after any fixes below: 4 of 4 cases pass.
## Findings
1. Fixed: --max-time 8 is now 15 in the two cases that need the sign-in line, for a slow runner.
2. Fixed: the PKCE and device agent recipes did not link here, and this one did not link to PKCE. All now do.
