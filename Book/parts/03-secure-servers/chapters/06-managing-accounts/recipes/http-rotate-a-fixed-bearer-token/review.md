<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-rotate-a-fixed-bearer-token
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc and verified.yml, with the pins in .rel/p23 (surl 0.1.16, curl 8.22.0) on windows, 2026-12-04: after the fixes lint.py has 0 findings, verify.py passes 10 of 10 cases and build.py builds.

## Findings

All fixed by the reviewer. The nine cases already there are unchanged.

1. Missing case, added: `control-token-required`. The Discussion said every request to the control endpoint must carry its token, with no case for a refusal. The new case sends an add with no `Authorization` header and one with `Bearer token-two`; both are answered 401. The Discussion now says so for an add. The wider "every request" sentence remains, and only the add is tested for refusal.
2. Truth: the Discussion told the reader to move clients to the new token "before the `PUT`". `token-two` is not set until the `PUT`. Rewritten: switch clients straight after it and expect refusals until they have switched. A probe outside the cases got 401 for `token-two` after the add and before any `PUT`.
3. Fitness: the Problem asks to see the old token refused, and the Solution showed no command for that after the replacement. Added the `curl` command with `token-one`, with the 401 and 200 that case `rotated` checks.
4. Truth: "keeps the token off the command line" was misleading, since the solution line carries the control token and `token-one`. Narrowed to the new token in that request's arguments, and added that the other two are visible.
5. Truth: "The log shows the change without showing a token" now says "either API token", which is what case `tokens-not-in-log` checks.
6. Options: added why `-s`, `-o`, `-w` and `--cacert` are repeated after `--next`.
7. Exit codes: added that `curl` exits 0 on the 401 and 409 answers (cases `rotated` and `second-add-refused`).
8. Clarity: the advice to test a removal with the old token now gives its reason, that a GET with no token was already refused while the token was set.
9. Acronym: API is now spelled out at its first use, in the Problem.
10. Accuracy: the certificate is made by the `openssl` line, which is not the first line of the generated block.
