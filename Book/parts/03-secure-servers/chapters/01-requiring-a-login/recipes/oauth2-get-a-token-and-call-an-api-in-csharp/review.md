<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-get-a-token-and-call-an-api-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs, the generated solution block and verified.yml (status verified, Windows only, 8 of 8 cases pass; I did not re-run verify.py), and the sibling console recipe for the cross-reference. This replaces an earlier review whose findings referred to Discussion text that is no longer in the recipe. I changed no case.

Findings:

1. (Items 4, 5, 12) The `token-request` claim says the token request "is a POST". Nothing checks the method: `StandInTokenServer` never reads `HttpMethod`, and the case prints only the scheme and the form body. The Basic credentials are proved indirectly (the stand-in refuses anything but `app:s3cret`), the POST is not. To satisfy: make the stand-in refuse a non-POST, or print the method in `what-is-sent`; or drop "POST" from the claim and from "`Curl.Api` posts" in the Discussion. Left for the author, since it changes a case.

2. (Item 1) The Problem says Curl.Api should "ask again when it has expired". Only a 1-second `expires_in` is tested. The Discussion already says the 30-second margin is cited from curl-adr-1034 and untested; that is honest, so no change needed, only noted.

3. (Items 4, 6) "`SurlAccount` with an empty user name makes its password the one Bearer token the API accepts" has no case of its own. The solution case implies it (the API answers 200 only with that token); no case shows the API refusing another token. Acceptable as a restatement of the solution; add a refusal case if the book wants the claim to stand alone.

4. (Item 7) The self-signed certificate is trusted by explicit `CurlTlsPeerOptions`, and the Discussion says verification stays on. No case shows verification refusing an untrusted certificate. The claim is modest; no loosening option is named. Optional case.

5. (Item 12) verified.yml lists Windows only; the recipe.yml header says so too. This is a verification gap, not a prose fault; the verifier lane owns it.

Minor fixes I made to recipe.adoc (no case changed):

- Item 14: split the stand-in paragraph (about 75 words, two ideas) into two.
- Item 3: the program passes `oauth2-token-cache` in the solution case too, which a reader might take as required. Added one sentence saying the program names a fresh temporary folder in every other case so the test leaves the reader's own cache alone.
- Item 13: the pointer to the console recipe for people signing in now says that recipe names the `curl` flows for it and that this recipe has not tried them through `Curl.Api`, so it does not imply `Curl.Api` offers them.

Checked and fine: Problem is in the reader's words and findable by title (items 2, 11); the Discussion's claims map to cases `solution`, `cached`, `expired`, `no-cache`, `scope`, `wrong-secret` and `client-id-needed` (4); every option used appears with its effect here (6); the token endpoint's refusal is explained (7); acronyms API, ID, HTTP, HTTPS, TLS spelled out on first use (9); no "simply", "just" or exclamation marks (10); the recipe reads alone, with cross-references as pointers (8); the three linked recipe anchors exist.
