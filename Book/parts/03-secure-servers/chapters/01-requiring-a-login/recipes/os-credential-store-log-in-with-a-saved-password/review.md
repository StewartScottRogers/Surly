<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: os-credential-store-log-in-with-a-saved-password

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14) and Book/AI.md, reading recipe.yml, recipe.adoc and verified.yml (status verified, surl 0.1.18, curl 8.23.0, Windows, 8 of 8 cases pass, 2026-12-11), and the bibliography entries curl-adr-1144, ms-cmdkey and rfc7616. verify.py was not re-run; lint.py reports nothing for this recipe after the fixes.

1. Items 2 and 11 (fixed). The Problem named the option, `--user-from-keychain`, which a reader with this problem does not yet know and would not search for. Rewritten in the reader's words: no password on `curl`'s command line or in a script; log in with a user name and password saved in the system's credential store, naming the three stores. The option is still named in the Solution's first sentence.

2. Item 14 (fixed). Three Discussion paragraphs ran past 60 words (89, 67 and 66). Split each at its idea boundary: what the option does / how the name is chosen / what `-sS`, `-o` and `-w` do; the Windows store / the macOS and Linux stores; what `cmdkey` does / why the script's password on `cmdkey`'s line is acceptable here. No sentence changed. Every paragraph is now 58 words or fewer.

3. Item 13 (fixed). The recipe did not say when not to use it. Added a closing Discussion paragraph and a See Also line: a server that takes a token, not a user name and password, is served by `http-accept-a-bearer-token` and `oauth2-get-a-token-and-call-an-api`; a machine with no credential store to count on, such as a build runner, is the wrong place for this recipe, which is why the cases run on Windows only (restating the reason in recipe.yml's header). The paragraph makes no claim about either program's behaviour, so no case was needed.

4. Items 4 and 5 (no change). Every behavioural claim has a case: the solution, `no-login`, `saved-password-is-sent`, both `replaces-u-*` cases, `no-such-credential` (including that `curl` fails before connecting, by aiming at port 1), `basic-in-clear-refused` and `extensions-off`. The macOS keychain and libsecret claims have no case, and say so, but are cited to curl-adr-1144; the `cmdkey` prompting behaviour is cited to ms-cmdkey. That neither name nor password appears on `curl`'s command line is a plain reading of the command shown.

5. Items 1, 3, 6 to 10 and 12 (no change). The Solution solves the stated Problem; `--digest` is not there only for the test, and the Discussion says why it is needed (`surl` refuses Basic over plain HTTP, with its case and a link). Every option used is explained as it acts here. Acronyms (POSIX, HTTP) are spelled out on first use; the voice is plain, with no exclamation marks, "simply" or "just". The claims are specific enough to port: names, exit codes 0, 2 and 67, status codes 401 and 403, and the message prefix are all stated.

No cases were added or changed.
