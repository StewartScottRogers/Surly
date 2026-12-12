<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ratelimit-pace-wait-for-a-rate-limit-to-reset-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, after `lint.py` (no findings for this recipe) and `verify.py` (re-run with the newest `.rel` pins on Windows: verified, all five cases pass).

1. Fix made (items 14, 4): the Discussion paragraphs on the two RateLimit fields, on the `HttpListener` API, on the hold, and on the client owning the pace each held more than one idea and ran past 60 words. I split each into two. No wording of a claim changed, apart from item 2 below.
2. Fix made (item 4): the Discussion said the client holds requests "to that origin (scheme, host and port)", and that the third request goes "three seconds after the second". No case measures either: the cases show only the window the third request lands in. I removed the origin clause and said "after the first window has ended", which `solution` and `policy-window` do prove. If the author wants the origin scope or the timing stated, each needs a case first.
3. Fix made (item 8): the opening of the Discussion said "The API is the one in" the console recipe, which made that recipe a prerequisite. It now states the quota and the two fields itself. The console recipe stays in See Also and in the last paragraph.
4. Fix made (item 9): none needed; API, HTTP and the Structured Fields reference are spelled out on first use. Noted as checked.
5. Note, no change (item 3): `program.cs` creates a second `CurlClient` in every scenario, though only `other-client` uses it. It is harmless and keeps the one loop shared, but a reader of the solution sees an unused client. Left as it is; the author may split it out.
6. Note, no change (item 5): `verified.yml` lists Windows only, and the `recipe.yml` header says so. The Discussion makes no platform claim, so nothing is overstated. The recipe stays unpublished on the other two platforms until CI verifies it.
7. Checked, no finding: the Problem is in the reader's words and the Solution is one sentence plus the block (items 1, 2, 11). Every option used (`ExtensionOptions`, `ratelimit-pace`, `null` value) is explained as it is used here (item 6). Case ids and claims are specific enough to port (item 12). The when-not-to-use pointers, to the retry loop and to the console recipe, are present (item 13). Voice has no exclamation marks, "simply" or "just" (item 10). The 429 is explained as an answer that `SendAsync` returns, which the `without-the-option` case proves (item 7: the API's refusal is the draft's quota, not a Curl default, so no loosening option applies).
