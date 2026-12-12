<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: structured-fields-read-typed-response-fields-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (verified on Windows, all seven cases pass at Curl.Api 0.4.0-preview.20); verify.py was not re-run.

1. Fitness (1 to 3): the Solution does what the Problem asks, and `structured-fields` is the only option used. Accepted.
2. Truth (4 to 7): each Discussion claim maps to a case (`one-field`, `lines-are-joined`, `invalid-field`, `only-known-fields`, `without-the-option`, `surl-sends-none`). The type list (Decimal, Date, Display String and so on) has no case but restates <<rfc9651>>. Why a broken field is ignored is cited to the RFC. Accepted.
3. Reader (8 to 10): readable alone, no acronym left unexplained, voice is dry, no banned words. Accepted.
4. Machine (11, 12): the Problem and case claims are specific enough to port. Accepted.
5. When not to use (13): the console twin is named and linked. Accepted.
6. Item 14, minor fix made: two Discussion paragraphs carried two ideas each and ran about 60 words. I split the invalid-field paragraph (broken value, then the other fields still read) and the `Cache-Control` paragraph (no known field, then request without the option). No wording changed.
7. Note, not a fault: only Windows outputs have been run, as the recipe's header comment says; the other platforms are for CI. No cases were added or changed.
