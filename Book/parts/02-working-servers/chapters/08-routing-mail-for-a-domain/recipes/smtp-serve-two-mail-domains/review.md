<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-serve-two-mail-domains
Verdict: accept with fixes
Checked against REVIEW.md, `surl --manual` and runs of surl 0.1.16 (`.rel/p23`) with curl 8.22.0 on windows, 2026-12-03: lint 0 findings; the 9 original cases passed as written, and all 12 pass after the fixes below.

## Findings
1. Fixed. The Discussion said a server that took mail for any domain "would be an open relay, passing on whatever a stranger gave it, so the refusal is the default". No case showed it, and it does not describe `surl`: started without `--mail-domain` it answers 250 for any domain, and in a trial run logged the message as discarded, no such account. The sentence is replaced: the check comes with `--mail-domain`.
2. Fixed. The loosening option was not named (rubric 7). The Discussion now names `--allow-anonymous` and says it drops the login and the domain check together.
3. Added cases, with no existing case changed: `no-domain-takes-any` and `anonymous-drops-domains`, for findings 1 and 2, and `missing-message` (exit 78), for the error `--retry-all-errors` is there to retry. To run them, `recipe.yml` gains two comparison servers, `no-domain` and `anonymous`, the surl options `--user` and `--allow-anonymous`, and exit code 78. The Solution block still starts only the main server.
4. Fixed. "so a sender cannot use the server to learn which addresses exist" claimed more than the cases show. It now says the reply does not tell the sender that there is no such mailbox.
5. Fixed. `-w "%{response_code}"` prints the code of the last reply, not the reply.
6. Fixed. Simple Mail Transfer Protocol (SMTP) is spelled out, and the `/one.test` path of the `smtp` address, which was unexplained, is described, citing curl-manual.
7. Left. `both-at-once` retries only the read of bo@two.test and then reads bo@one.test once. It passed in both runs; if it ever fails, the cause to check first is delivery order. A fix means changing the case, which a reviewer may not do.
8. Left, outside this recipe. The Discussion of `smtp-serve-two-mail-domains-in-csharp` and `-from-an-agent`, and of the `smtp-catch-mail-for-unknown-addresses` and `smtp-send-despite-a-bad-recipient` triplets, matches a search for "open relay" or "which addresses exist" (line 20, 26 or 28 of each `recipe.adoc`). They should be checked for findings 1 and 4.
