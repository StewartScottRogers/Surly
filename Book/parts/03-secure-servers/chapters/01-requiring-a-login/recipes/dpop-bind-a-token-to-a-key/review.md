<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dpop-bind-a-token-to-a-key

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, Book/AI.md, recipe.yml, recipe.adoc and verified.yml, with `verify.py dpop-bind-a-token-to-a-key` run on Windows against the p33 pins (surl 0.1.18, Curl v0.4.0-preview.17): verified, 15 of 15 cases pass, the added one included. Lint reports nothing for this recipe but the two See Also links below.

1. Truth (item 4), fixed. The Discussion said that to get a token "`curl` runs an OAuth 2.0 flow with `--dpop` too, and the token request carries a proof". No case here shows a proof on a token request, and `oauth2-get-a-token-and-call-an-api` has no `--dpop` case either. Reworded to: getting one is a separate step, from an OAuth 2.0 authorization server, with the link to the flows `curl` runs. A case on a DPoP token request would let the original sentence back in.
2. Truth (item 4), case added. `token-as-dpop` claims a `DPoP` field beside the token that `-v` shows in full, but checks only the `Authorization: DPoP` line. Added case `verbose-shows-the-proof`: `-v` standard error has a line `> DPoP: ` followed by a three-part JWT. It passes. No existing case was changed.
3. Item 7, no change. The Bearer refusal is the stand-in's, and its reason (a copied token alone must not work) is in the first paragraph. There is no loosening option to name because the front is the book's stand-in, not a `surl` feature; the recipe says so plainly.
4. Platforms, no change. verified.yml lists Windows only, as the recipe.yml header comment admits. Linux and macOS runs are owed before the recipe leaves this state.
5. Reader (item 9), fixed. SHA-256 was not spelled out; it now reads "the Secure Hash Algorithm SHA-256".
6. Reader (item 8), nit, no change. See Also points at `dpop-bind-a-token-to-a-key-in-csharp` and `-from-an-agent`, which do not exist yet; the site marks such links as to come, so this is not a fault.

Items 1, 2, 3, 5, 6, 10 to 14 pass: the Solution is the smallest pair of options that does the job; every option used is explained for this recipe; every acronym (API, DPoP, PEM, ES256, JWT, URL, HTTPS, TLS) is spelled out, SHA-256 now too, on first use; no Discussion paragraph passes 52 words; the voice is dry with no banned words; the recipe names when to use `http-accept-a-bearer-token` instead.
