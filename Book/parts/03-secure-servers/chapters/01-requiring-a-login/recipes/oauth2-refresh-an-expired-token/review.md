<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-refresh-an-expired-token

Verdict: ready for an independent review. This is the writer's own check, not that review.

Checked against surl 0.4.0-preview.32 (0e5e7df753) and curl 0.4.0-preview.31 (1aacee858f), Windows only: 10 of 10 cases pass, twice; lint clean; the generated Solution read.

1. The sign-in is played by a second curl in sign-in.sh, since a refresh token needs a person; surl has no page.
2. Expiry is shown by floors only: sleep 11 for a 10 second token, sleep 2 for a 1 second refresh token.
3. A refused refresh is not reported by curl, which signs in again; the Discussion warns of the hang.
