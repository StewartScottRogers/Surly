<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: quic-migrate-keep-a-download-going-across-networks-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, migrate-a-download.cs and verified.yml (status verified, 2026-12-11, Windows only; the Linux and macOS case is skipped). I did not re-run verify.py.

1. Fitness (items 1 to 3): the Solution does what the Problem says: turn on `quic-migrate` through `ExtensionOptions`, get the file whole over HTTP/3, and see the server record QUIC. The title promises more ("keeping a download going when the network changes") than any case proves; the Discussion says so plainly. The key cannot change, so this stays. Accepted.
2. Item 4/5, fixed in prose: the Discussion said the server-failure outcome occurs "with or without the option", and that a server-caused failure "ends as it would without the option". No case runs the refused request without the option. I reworded both to what the cases show (the failure with `quic-migrate` and `Http3Only`, and that the option does not act on it).
3. Item 4, needs the author: the claim text of case `server-failure-on-linux-and-macos` in recipe.yml ends "as it does without the option". It is the same unproven claim, and the generated claims block repeats it. I may not change cases. Either add a refused-without-option case or drop that clause.
4. Item 5, needs the author: "This works the same on Linux, macOS and Windows" in the Solution rests on a Windows-only verification; the Linux and macOS case is skipped. Re-verify on the other two platforms, or soften the sentence.
5. Item 6, fixed: `CertificateFile`, `KeyFile`, `ListenUrls` (port 0) and the absence of `--http3` as the reason the refused case has no HTTP/3 listener were not explained. Added, each tied to a case or to the program.
6. Item 7, fixed: the no-HTTP/3 refusal now says the server serves no HTTP/3 unless started with `--http3`. No loosening option applies to the client side beyond that.
7. Item 9, fixed: TCP was used before it was spelled out, and HTTP/2 was never spelled out. Both are now spelled out at first use. QUIC is a name, not an initialism, and is left as is.
8. Item 14, fixed: three Discussion paragraphs ran well past 60 words and held several ideas each. Split into 10 short paragraphs, one idea each. Wording kept.
9. Items 8, 10, 11, 12, 13: the recipe reads alone, has no exclamation marks, "simply" or "just", the Problem is one machine-decidable sentence, and the case ids and claims are specific enough to port. The Discussion says when not to use it (a real change of address) and the See Also links the console and agent versions and the Alt-Svc client. No link to a recipe that does drop an interface exists; none was found. All five bibliography keys exist.

Fixes I made are all in recipe.adoc, none in recipe.yml.
