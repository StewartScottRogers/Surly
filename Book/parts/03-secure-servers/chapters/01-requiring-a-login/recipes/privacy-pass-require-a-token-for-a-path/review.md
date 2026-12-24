<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: privacy-pass-require-a-token-for-a-path
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31, 2026-12-24, Windows only, after any fixes below: 10 of 10 cases pass.
## Findings
1. Nothing changed. The two-server form, which keeps --allow-anonymous off the server that guards the file, has a case.
2. Seen by hand, no case: the issuer's key identifier printed after 'Listening on'.
3. No case: an issuer started again without --privacy-pass-key has a new key. wrong-issuer shows the same refusal.
4. The Git Bash note comes from the writer's probe, not a case.
