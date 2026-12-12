<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dpop-bind-a-token-to-a-key-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (verified 2026-12-11, 11 of 11 cases pass, Windows only); `build/lint.py` reports nothing for this recipe and every cross-reference resolves. I did not re-run `verify.py`. No case was changed or added.

Minor fixes I made in recipe.adoc (prose only):

1. Item 14: split every Discussion paragraph over about 60 words (extension options, proof, nonce, replay, refusals, stand-in) into paragraphs of one idea each, with no wording lost.
2. Item 9: spelled out JavaScript Object Notation (JSON) and Hypertext Transfer Protocol (HTTP) on first use; HTTPS is now explained as HTTP carried over Transport Layer Security (TLS) rather than spelled out on its own. Defined "nonce" where it first appears.
3. Item 10: removed "just" ("the proof the gate just accepted" is now "last accepted").
4. Items 4 and 5: removed "`Code` says how". The cases match message text only, so the `Code` claim had no case; the Discussion now says the cases check the message text, not `Code`. Also replaced "A stolen request is good once" with "A copied proof is refused once its identifier is spent", which is what the replay case shows. "Never the private member" became "no private member".
5. Item 4: the claim that `surl` has no DPoP resource server had no case in this recipe; it now points to the console recipe, which holds the case (`surl-alone-refuses-dpop`).
6. Item 6: added what `surl --directory`, `--cert` and `--key` do here; they were used but not described.

Findings left for the author:

7. Item 1: the Problem says the test must also "check that a request replayed without a fresh proof is refused", but the Solution only makes the call. The replay appears only as a case and in the Discussion. Either cut that clause from the Problem or put the replay in the Solution.
8. Item 5: "the messages are the ones the command line prints" (the case claims `value-required` and `unknown-option` say "as the command line refuses it") is not tested against the command line in this recipe. The claims only match substrings. Reword the two case claims, or point to the console recipe's cases.
9. Item 12: `value-required` matches only the substring `dpop`, which is weak enough that nearly any dpop-related message would pass. A tighter `stdout-contains` would let a port implement from the case alone.
10. Item 7: the gate's refusals (spent identifier, wrong nonce, wrong scheme) are the stand-in's behaviour. The Discussion says so, but it does not say which are defaults a real server may loosen (for example, a server that keeps no identifiers cannot refuse replays). One sentence would do.
11. Verified on Windows only (`verified.yml`, platforms: windows). The recipe is not ready to be called published until Linux and macOS pass.
