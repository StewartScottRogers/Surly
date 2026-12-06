<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-tell-a-clean-close-from-a-reset

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12, with recipe.yml, recipe.adoc and verified.yml read in full, and `verify.py http-tell-a-clean-close-from-a-reset` re-run on the pinned .rel/p26 programs (surl 0.1.16, curl 8.23.0): verified on Windows, all five cases pass.

1. Fitness (1 to 3): the Problem is the reader's, the Solution answers it with the simplest pair of rules (`drop` with `after-bytes`, `close=graceful` or the default). Every option used (`-v`, `--log-file`, `--directory`, `--fault`, `-s`, `-S`, `-o`, `-w`, `--max-time`) is explained here. No option exists only for the test.
2. Truth (4 to 6): the exit codes, the 213-byte head, 999,787 body bytes, the byte-for-byte prefix, the reset's bounded count and the two log lines each have a case. The reset and log cases are skipped on macOS, and the Discussion says why.
3. Fixed (minor, in recipe.adoc): "with a FIN" used an unexpanded acronym (item 9). It now says what a FIN is, with Transmission Control Protocol spelled out.
4. Fixed (minor, in recipe.adoc): the `close_notify`-over-TLS sentence stated a behaviour no case covers (items 4 and 5), and it spelled TLS out after using it. It is now attributed to the surl readme, marked as untested here, and TLS is expanded before its abbreviation.
5. Not changed, for the author: "a resume can start at that byte" and "surl warns on start" are untested restatements of the readme and the cross-referenced recipe. Both are cited or linked, so I left them. A case on the start-up warning would close the gap if wanted; I did not add one.
6. Machine (11 and 12): the case ids and claims are specific (exact bytes, exit codes and the log text); a port could implement from them alone.
