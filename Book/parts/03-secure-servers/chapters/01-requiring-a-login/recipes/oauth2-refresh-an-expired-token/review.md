<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-refresh-an-expired-token
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31, 2026-12-24, Windows only, after any fixes below: 10 of 10 cases pass.
## Findings
1. Expiry is tested by floors only: every wait is longer than the lifetime, and none has to end in time. The one ceiling is the 10 seconds a fresh access token has to reach the API, within one curl run.
2. Fixed: the two cases that end at --max-time gave curl 8 seconds to be refused and print the sign-in line. A slow runner now has 15.
3. Open, small: surl refuses a used refresh token and leaves the newer one alone (read in the source). Some real servers revoke both. A sentence with a source would help the reader who plans for the copied cache.
4. Links to and from the PKCE and device recipes are in place.
