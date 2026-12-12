<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: privacy-pass-answer-a-private-token-challenge-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, 12 of 12 cases pass, Windows only, Surly.Curl.Api 0.4.0-preview.19, 2026-12-11). I did not re-run verify.py. lint.py reports nothing for this recipe; its 19 findings belong to other recipes.

Fixes I made (prose only, no case changed or added):

1. Item 9: "HTTP status" was used without being spelled out. It now reads "Hypertext Transfer Protocol (HTTP) status" at first use.
2. Item 14: four Discussion paragraphs ran past about 60 words or held two ideas. I split them with no change of wording:
   - the `ExtensionOptions` paragraph, into the option and the retry;
   - the "Each `SendAsync`" paragraph, into one token per request and the unchallenged answer;
   - the stand-in paragraph, into what it replaces and what it does at start-up;
   - the origin paragraph, into how the origin challenges and what the issuer's extra addresses are for.

Findings left for the author (none blocks acceptance):

3. Item 7: the Discussion says that without the option the challenge goes unanswered, but not why that is the default. The reason is probably that `CurlClient` should not contact an issuer it was not told to trust. No case proves that, so I did not write it. Either add one sentence once the author confirms the reason, or leave it.
4. Items 4 and 12: the claim that the stand-in makes a fresh 2048-bit key at each start has no case. It describes the fixture, not Curl.Api, and the stand-in's header comment shows it, so I left it. A port needs nothing from it.
5. Verification covers Windows only (verified.yml lists `windows`). The recipe.yml header says so. Linux and macOS runs are still due before the recipe counts as passing everywhere (ADR-0028).
6. Items 1 and 3: nothing to change. The Solution is the single option `privacy-pass` set to the issuer's request URL, with no extra option. The Problem is in the reader's words and the title matches a search. Item 13: the closing paragraph names the OAuth 2.0 recipe for a site that wants an access token, and See Also links the console and agent versions.

Checks that came out clean:

- Items 4 and 5: every Discussion claim maps to a case. Challenge and retry map to challenge-answered. Blinding maps to token-contents (issuer saw these bytes: False). Directory discovery maps to issuer-origin-discovers. One token per request maps to one-token-per-request. Unchallenged answers and a silent issuer map to no-challenge-no-issuer, because the program prints the issuer log after the body and expects it empty. The unanswered 401 maps to without-the-option. The error codes map to issuer-refuses, issuer-forges, issuer-unreachable, not-a-url and value-required. The paragraph saying the status of an unchallenged answer is sometimes 0 is hedged ("no case here claims is right") and matches the comment in program.cs.
- Item 6: the only option used is `privacy-pass`, and it is explained for this use.
- Item 10: no exclamation marks, no "simply" or "just"; the voice is dry.
- Item 11: the one-sentence Problem is enough for an index to match on (401, `PrivateToken`, C#, `Curl.Api`, token from an issuer).
- Item 12: case ids and claims name the exact outputs and `CurlException` codes (`LoginDenied`, `WeirdServerReply`, `CouldntConnect`, `FailedInit`), so a port can implement from them.
- All seven bibliography keys cited exist in references/bibliography.adoc.
