<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks5-reach-test-services-through-socks-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, through-socks.cs and verified.yml (verified 2026-12-06 on windows: Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.11, both cases pass). I did not re-run verify.py.

1. Fixed (minor): SOCKS5 was never spelled out in the Problem. It now reads "Socket Secure version 5 (SOCKS5)" (rubric 9).
2. Fixed (minor): the Discussion said `Timeout` makes a call the proxy cannot complete fail rather than hang. No case exercises that, so it was a guess (rubric 4, 5). It now says the timeout is set to twenty seconds and that no case here exercises it.
3. Fixed (minor): the refusal paragraph did not say why the anonymous login is refused or which option loosens it (rubric 7). It now says surl refuses anonymous logins unless `AllowAnonymous` is set, which the two servers in the program show (one with it, one without).
4. Left as is: "the proxy asks for no login" restates the `answered 05 00` text in the log (RFC 1928, no authentication required), so it has a basis.
5. Fitness, truth and machine checks pass: the Solution matches the Problem, the cases name the three connections and the refused call specifically enough to port, and the voice is clean. No cases were added or changed.
