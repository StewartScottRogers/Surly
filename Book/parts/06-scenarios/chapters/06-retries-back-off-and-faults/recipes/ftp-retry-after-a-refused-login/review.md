<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-retry-after-a-refused-login

Verdict: accept with fixes

Checked against Book/REVIEW.md (all twelve points), recipe.yml, recipe.adoc and verified.yml (status verified, all 16 cases pass, surl 0.1.16, curl 8.23.0, windows, 2026-12-05; not re-run). The four See Also targets exist.

## Findings

All fixed by the reviewer in recipe.adoc. No case was changed or added.

1. Truth (4, 5): "as every password over plain `ftp://` is" claimed "every" with no case. Now "as a password over plain `ftp://` is".
2. Truth (4): "`refuse-login` refuses a login whatever the password" had no case; the cases only show the rule refusing the correct password. Now "`refuse-login` refuses a login".
3. Voice (10): the sentence "The server keeps its own account." said nothing the paragraph needed and read as a non sequitur. Removed; the paragraph now opens on `-v`.

Passed without comment: the Problem is the reader's and searchable (1, 2, 11); the Solution is the smallest pair of commands that shows a refusal and a retry (3); every option used is explained for this recipe (6); the plaintext refusal states why it is the default and which option loosens it (7); FTP, HTTP and TLS are spelled out on first use (9); no exclamation marks, "simply" or "just" (10); case ids and claims are specific enough to port from (12).
