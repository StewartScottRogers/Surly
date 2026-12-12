<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-run-http3-through-a-masque-proxy-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, through-the-proxy.cs and verified.yml (verified 2026-12-11, Windows only, all 7 cases pass; I did not re-run verify). Lint reports nothing for this recipe.

Minor fixes I made (no case changed):

1. Item 11 and 9: the Problem never said MASQUE, and "HTTP/3" was unexpanded until the Discussion. The Problem now spells out HTTP and names the MASQUE proxy (acronym expanded there); the Solution and Discussion no longer repeat the expansions.
2. Item 4: "the usual sign that the template was copied wrong" had no case; removed.
3. Item 5: "`Http3Only` means HTTP/3 or nothing" had no case (no failure case for it); reworded to "asks for HTTP/3 and no other version".
4. Item 14: three Discussion paragraphs ran past 60 words (the proof, the server side, the certificate); each split in two or three.

Passes without change:

5. Items 1 to 3: the Solution does what the Problem states; the Python proxy is the only way to test it, and the recipe says why.
6. Items 6, 7: every option used (`masque`, `Http3Only`, `--http3`, `RecordExchanges`, certificate options) is explained as used here; the proxy's 403 and 404 refusals are cases.
7. Items 8, 10, 13: readable alone; no exclamation marks, "simply" or "just"; names the TCP-only proxy and the no-proxy recipes as alternatives and CONNECT-IP as the console twin's.
8. Item 12: case ids and claims carry the exact exception codes and messages, enough to port.

Not proved by any case, left as written: that `Curl.Api` has no other property for this proxy (a statement about the API surface, not behaviour).
