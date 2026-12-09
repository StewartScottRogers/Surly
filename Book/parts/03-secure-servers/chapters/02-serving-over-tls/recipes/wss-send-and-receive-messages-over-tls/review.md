<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wss-send-and-receive-messages-over-tls

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc, verified.yml and the generated claims and solution blocks. verified.yml shows all four cases passing (surl 0.1.18, curl 8.23.0), on Windows only; I did not re-run verify.

Fixes made (minor, in recipe.adoc):

1. The prose said the second `surl` listens on port `8082`. The generated blocks put it on `8081`. Changed to `8081` (item 4, a claim that did not match the cases).
2. The Discussion said curl exits `60` "before sending anything". The case proves exit 60 and empty stdout, not that nothing was sent. Changed to "exits `60` and prints nothing" (items 4 and 5).

Findings left for the author (none blocks acceptance):

3. The case `untrusted-certificate` claims "with no message sent". Its expectations (exit 60, empty stdout) do not show that. I may not change cases; either drop "with no message sent" from the claim or add a server-side assertion if the schema allows one.
4. `wss` is never expanded (WebSocket Secure) on first use; `TLS`, `HTTP` and `WebSocket` are handled. Item 9, optional.
5. Verified on one platform (Windows). Not a defect of the recipe, but the chapter should not be treated as three-platform until verify has run elsewhere.

Checked and fine: Problem is in the reader's words and the title and first sentence would be found by a search for wss messaging (1, 2, 11); the solution is the simplest pair of commands, and `-k` and the second server are marked as optional or test-only (3); every option used (`--ws-echo`, `--cert`, `--key`, `--directory`, `-T`, `-s`, `-m`, `--cacert`, `-k`) is explained as it works here (6); the 60 refusal gives its reason and the `-k` loosening (7); the recipe reads alone, with cross-references as pointers (8); no exclamation marks, "simply" or "just" (10); case ids and claims are specific enough to port from (12).
