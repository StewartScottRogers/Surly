<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dpop-demand-a-proof-with-every-token
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31, 2026-12-24, Windows only, after any fixes below: 14 of 14 cases pass.
## Findings
1. Fixed: the text opened with '--dpop-required is the whole of it' and came to the open server later. It now says plainly that the option alone still serves a request with no token; open-without-an-account shows it.
2. No case depends on a token expiring: issued tokens last the default hour.
3. PS256 is offered by surl, but curl cannot send it; no case claims it.
