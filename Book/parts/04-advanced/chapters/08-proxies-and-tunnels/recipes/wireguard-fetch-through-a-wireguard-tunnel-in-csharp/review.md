<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-fetch-through-a-wireguard-tunnel-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, through-the-tunnel.cs and verified.yml (verified, all 8 cases pass, 2026-12-11, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19). I did not re-run verify.py. lint.py reports no finding for this recipe.

Minor fixes I made (prose only; no case changed or added):

1. Item 14: split four Discussion paragraphs of more than 60 words (WireGuard and `wg-quick`; `ExtensionOptions`; the two sections of the file; the in-process server) into one idea each.
2. Item 4: removed "Without a connect timeout the wait is libcurl's built-in 300 seconds". No case tests it. It now says "Set one: this recipe did not test how long the wait lasts without it."
3. Item 4: removed "A timeout through a tunnel that should work is the first sign that the keys do not match". No case supports it as a general rule.
4. Item 4: removed "so the service is encrypted twice" from the `https` paragraph. The case proves only that the handshake fails against a plain HTTP service.
5. Item 5: "Every address inside `10.8.0.0/24`" became "An address inside"; "Every failure arrives" became "Each failure here arrives"; "this is the only way in" became "the option goes in this way here". The cases test two addresses and these failures, not "every" or "only".
6. Item 4: replaced the Windows reserved-UDP-port explanation with what the program does; no case covers that claim.
7. Item 4: "That holds even for 127.0.0.1" became "The same holds for 127.0.0.1", matching the `outside-tunnel` case.

Findings left for the author:

8. Item 7: the `outside-tunnel`, `no-resolver` and `stranger` refusals say why they happen, but name no option that would loosen them. If the client has none, one sentence saying so would close the item.
9. Item 5: the claim "the client never asks the system's resolver" ("never") rests on one case, `no-resolver`, which shows localhost failing with no DNS line. It is in the case claim too. Consider "does not" in both.
10. Item 1: Solution is one sentence, an unusual paragraph about the Python peer, then the code. The peer source is long, but the AI.md rule is one sentence then the generated block. Acceptable given the 8 cases pass and the peer is a fixture; the author may want to shorten it.
11. Items 8, 9 and 13 pass: the recipe reads alone, spells out its acronyms, names the wrong-recipe cases and links the two sibling proxy recipes (both exist). Items 10 to 12 pass: no exclamation marks, "simply" or "just", and the case ids and claims are specific enough to port.
