<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: quic-migrate-keep-a-download-going-across-networks-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, migrate-a-download.cs and verified.yml, and running `verify.py` on this recipe with the newest `.rel/p*` pins (result: verified, on Windows; the Linux and macOS case is skipped here and left to CI).

1. Items 1 to 3, accepted: the Solution does what the Problem says (turn on `quic-migrate` through `ExtensionOptions`, get the file whole over HTTP/3, see the server record QUIC). The title promises more than any case proves (a real change of network); the Discussion says so and names the wrong-recipe case. The key cannot change, so this stays. The warm-up is explained and not only there for the test.
2. Items 4 and 5, fixed: the Discussion said Curl moves a transfer "only when" the path is lost, with no case and no citation. Reworded to "when", cited to `curl-adr-1150`. "Needs administrator rights" became "usually needs", since no case shows it.
3. Item 5, fixed: "This works the same on Linux, macOS and Windows" was untrue of the refused request (56 on Windows, 7 or 55 elsewhere) and was verified on Windows only. It now says the Solution is the same and only the no-HTTP/3 failure differs.
4. Item 5, note for the author, not changed: case `off-the-same` claims the option "changes nothing a reader can see". Only status, version, body and transport are compared. The Discussion states exactly that; the case claim is wider. Narrow it if you wish. The claim that the first QUIC handshake is slow is likewise a program comment, with no case.
5. Items 6 and 7, accepted: every option used (`ExtensionOptions`, `HttpVersion`, `CertificateAuthorityBlob`, `CertificateFile`, `KeyFile`, `ListenUrls`, `AdditionalArguments`, `RecordExchanges`) is explained as used here. The refusal without `--http3` is covered by the `refused` cases and says what turns HTTP/3 on.
6. Item 14, fixed: two paragraphs ran past 60 words with several ideas (the cannot-show-the-move paragraph, and the no-HTTP/3 failure paragraph). Split into short ones; wording kept.
7. Items 8 to 13, accepted: readable alone, acronyms spelled out at first use (UDP, TCP, HTTP/2, HTTP/3; QUIC is a name), no exclamation marks, "simply" or "just", the Problem is one machine-decidable sentence, case ids and claims are specific enough to port, and the Discussion says when not to use it (a real change of address). All five bibliography keys exist.

Fixes made are all in recipe.adoc; recipe.yml was not changed.
