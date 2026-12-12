<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: certificate-transparency-require-a-logged-certificate-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (verified on Windows only, all 10 cases pass; I did not re-run verify.py). lint.py reports nothing for this recipe.

1. Fitness (1 to 3): the Problem and Solution match. Solution is one `require-sct` entry in `ExtensionOptions`, the simplest route. Nothing in `program.cs` exists only to pass the test. `NoRevoke` is Windows-only and explained.
2. Truth (4, 5), fixed: the Discussion said the check "can only add a refusal", and no case shows that. I reworded it to "runs on top of the usual chain check". The time-not-in-future and log-signature rules have no case of their own. They stay because each cites `curl-adr-1129`, so they are cited claims, not guesses.
3. Truth (5), fixed: "a missing list never lets a chain through" used "never". I reworded it to "a missing or invalid list does not let a chain through", which the `list-missing` and `list-not-json` cases cover.
4. Truth (4), fixed: "refused before anything is sent" is not shown by the `needs-a-list` case, which checks only the message text. I dropped "before anything is sent".
5. Reader (14), fixed: three Discussion paragraphs ran past 60 words. I split the log-and-setup paragraph and the fail-closed paragraph. The no-value text is now its own paragraph. I did not change any cases.
6. Reader (8, 9): the recipe reads alone. CT, SCT, TLS and Elliptic Curve are spelled out on first use. The one cross-reference to `https-serve-a-certificate-chain` is a pointer only.
7. When not to use (13): present. A private authority's certificates need `https-serve-with-your-own-certificate`.
8. Machine (11, 12): the Problem is specific. Case ids and claims are specific enough to port. The `needs-a-list` claim is deliberately loose (`requires`), and the prose says why.
9. Not changed, for the author: `verified.yml` lists only Windows. The recipe cannot be `published` until Linux and macOS pass too (ADR-0028).
