<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: compression-dictionary-receive-a-dictionary-compressed-response

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `Book/AI.md`, `recipe.yml`, `recipe.adoc` and `verified.yml`. `lint.py` and `verify.py` were run on Windows with the pins in `.rel/p33` (surl 0.1.18, curl 8.23.0). All 12 cases pass, including the one this review added; the recipe reports `verified`.

1. **Added a missing case (item 4).** `surl-offers-none` backs the claim "surl sends no Use-As-Dictionary", but it fetches only `app.v2.js` with an empty store. That gives 252 bytes whether or not `surl` offers a dictionary, so the case did not prove the claim. Added `surl-sends-no-use-as-dictionary`: `curl -s -D - -o {{null}} …/app.v1.js | grep -ci "use-as-dictionary"`, which expects `0` and exit 1. Added `-D` to `curl-options`. Explained `-D -` and `grep -ci` in the `surl` paragraph, since lint requires each option to be explained (item 6). No existing case was changed.
2. **Fixed: universal claim (item 5).** "exit 61, the code `curl` gives any body it cannot decode" became "a body it cannot decode". Only `dcb` with the wrong hash is tested.
3. **Fixed: uncited claim (item 4).** "A real server compresses each response itself, and still only for a client that named a dictionary it knows" has no case. It describes the protocol, so it now cites `<<rfc9842>>`.
4. **Fixed: acronym (item 9).** URL is now spelled out on first use: "Uniform Resource Locators (URLs)".
5. **Fixed: paragraph length (item 14).** Six Discussion paragraphs ran over 60 words: 70, 76, 66, 67, 82 and 61. Each is now split at its second idea, with no words changed except "It serves" → "The fixture serves". The longest paragraph is now 56 words.
6. **Not fixed, for the author: forward links.** Lint reports that the See Also links to `…-in-csharp` and `…-from-an-agent` point at no recipe yet. These are the sibling recipes in the triplet (ADR-0023), not errors in this recipe. They resolve once those recipes exist, so publish this recipe with them or after them.
7. **Passes, no change:**
   - Items 1–3: the Solution is two commands sharing one store, and it solves the Problem as stated. `-w` is there to show the 55 bytes and is explained.
   - Item 7: there is no default to loosen. `surl` lacks the feature, which the Discussion says plainly. The exit-61 failure has its cause explained.
   - Items 10–13: the voice is plain, with no "just", "simply" or exclamation marks. The case ids and claims carry exact bytes, headers and hashes, enough to port from. The closing paragraph names `--compressed` alone for readers who want ordinary compression.
   - The fixture server is honest: it does not compress, and the Discussion says so. Decoding the precomputed streams back to `app.v2.js` is a sound proof that the stored dictionary was used.
