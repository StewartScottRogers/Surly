<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: os-credential-store-log-in-with-a-saved-password-in-csharp
Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (all six cases `pass` on Windows, 2026-12-11, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19). I did not re-run verify.py.

1. Fixed (item 4, 5): "whatever the password" (Basic refused with 403) had no case; the `basic-in-clear-refused` case uses the right password only. Removed the phrase.
2. Fixed (item 4): "not in ... its memory" had no case and cannot be shown by the test. Reworded to the program and its arguments.
3. Fixed (item 4): "The exception comes before any connection is made" had no case. Removed.
4. Fixed (item 9): "URL" was not spelled out. Now "Uniform Resource Locator (URL)".
5. Fixed (item 14): five Discussion paragraphs ran past 60 words. Split each into one idea; no wording otherwise changed.
6. Open (item 7): the Discussion says why Basic over plain HTTP is refused only by stating the refusal. It names no loosening option, and no case shows one. An author who knows the Surl.Api option that allows Basic in clear should add a case and the sentence; I could not verify one.
7. Open (item 12, minor): the macOS and libsecret sentence rests on ADR-1144 and is stated as not proved here, which is honest; no change needed.

Cases are untouched; none added. Items 1, 2, 3, 6, 8, 10, 11 and 13 pass: the Problem matches the Solution, the voice is plain, the recipe reads alone, and the token and build-runner cases name when not to use it.
