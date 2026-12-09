<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks4-reach-a-server-through-a-socks4-proxy-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md, by reading recipe.yml, recipe.adoc, socks4.cs and verified.yml (verified, all five cases pass, Windows only, Surl 0.1.18, Curl 0.4.0-preview.15); I did not re-run verify.py.

1. Fixed (rubric 5): the Discussion said `Proxy` (97) is "the code for every SOCKS failure". No case covers every failure. It now says the code the client gave a SOCKS failure here.
2. Fixed (rubric 4): "`Timeout` ... would fail fast" claimed a refusal that never came would fail, which no case proves. Replaced by a plain statement of what the program sets (20 seconds) and that no case reaches it. This also keeps the option in the Discussion (rubric 6).
3. Open, minor (rubric 7): the Discussion says the server refuses origins outside loopback but not why that is the default, nor which option, if any, loosens it. I found no such option in the sibling recipes, so I added nothing; the author should add a case and a sentence if one exists, or state that none is offered.
4. Open, minor (rubric 9): "SOCKS" is spelled out in the Problem; "SurlServer" and "CurlClient" are API names, fine. No other acronym problem found. Voice is clean: no exclamation marks, "simply" or "just".
5. Fitness (rubric 1 to 3): the Solution does what the Problem states (in-process proxy and origin, client through one, log read back). `socks4a`, outside, refused and socks5 cases are each claimed in the Discussion and each has a case. Cross-reference anchors in See Also exist. No cases were changed or added.
