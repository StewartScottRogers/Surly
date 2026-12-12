<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dane-check-a-certificate-against-tlsa-records-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, with recipe.yml (7 cases), recipe.adoc, program.cs and verified.yml (status verified, Windows only, dotnet 11.0.101, Surly.Surl.Api 0.1.18, Surly.Curl.Api 0.4.0-preview.19, 2026-12-11; all seven cases pass). I did not re-run verify.py. The three cross-referenced recipes exist.

Minor fixes I made (recipe.adoc only; no case changed, none added):

1. Item 14: the paragraph on `CurlClientOptions`, `Resolve`, `CertificateAuthorityFile` and `openssl` ran to about 100 words. Split into three paragraphs, one idea each.
2. Item 14: the TYPE52 paragraph ran to about 110 words. Split in two: how the record is written, then what its bytes mean and the wildcard.
3. Item 5: "answers for whatever port the server listens on" was an "every"-style claim; the `record-served` case shows one port. Now "for the port the server was given here".
4. Item 4/12: `127.0.0.1:55360` read as a fixed port, but the program takes a free one. The sentence now says it is an example.

Checked and fine:

5. Items 1, 2, 11: the Problem and Solution say the recipe shows the refusing side only, and the Discussion says what it cannot show (a signed, matching record). The title promises "checking"; the recipe is honest that it can only refuse. Acceptable.
6. Items 4, 5: every Discussion claim has a case (solution, without-dane, record-served, insecure-does-not-skip-dane, no-resolver-there, address-has-no-tlsa-name, zone-tlsa-by-name). The accepting-side and unsigned-zone claims are cited to curl-adr-1156 and flagged as not run here.
7. Items 6, 7: the options used are explained as they apply here. The refusal is explained (unsigned answer, roots built in), and `VerifyPeer = false` is stated not to loosen it.
8. Item 13: the wrong-choice paragraph points to the console recipe and says a signed zone is needed for the accepting side.
9. Items 9, 10: acronyms are spelled out on first use; no exclamation marks, "simply" or "just".

Not fixed, for the author (minor):

10. Item 6: `SurlServerOptions.Files` and `ListenUrls` are used in program.cs but only `ListenUrls` is touched on in the Discussion, and exit codes 0 and 1 (listed in recipe.yml) are not described. Adding one sentence on each would satisfy it.
11. The recipe is verified on Windows only; the book needs Linux and macOS before it counts as passing everywhere (ADR-0028). That is the verifier's work, not a prose fault.
