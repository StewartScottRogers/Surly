<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: encrypted-dns-look-up-names-over-tls-or-quic-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (verified 2026-12-11, Windows only, six cases pass, Surl 0.1.18, Curl 0.4.0-preview.19). I did not re-run verify.py. I confirmed the three cross-referenced recipes and the bibliography keys exist.

1. Fitness (items 1 to 3): pass. The Solution does what the Problem asks and no more. `insecure` is a documented option (`-k`) with its own case, not a test crutch.
2. Item 4, minor fix: the Discussion said `CertificateAuthorityBlob` "is not what the DoT lookup reads". No case tests it; the claim came only from a comment in recipe.yml. I removed the sentence. Suggested case, if the author wants it back: `blob-ignored`, a blob in place of the file, expecting curl error 6.
3. Item 4, minor fix: the Discussion said `dns-over-quic` takes neither the file nor `VerifyPeer = false`. The case `quic-ignores-trust` tests only the file. I reworded to what the case proves (given the same file, it does not trust the certificate) and kept the system trust store claim, which cites ADR-1070. A `VerifyPeer = false` over DoQ case is not there.
4. Item 5, minor fix: "the system resolver is never asked" and "never for a network you are hiding queries from" had no case. Replaced with "the name exists only in the seeded zone, so the DoT server is what resolves it" and "it accepts any certificate, so it is for a test only".
5. Item 7, minor fix: the untrusted refusal gave no reason. I added why it is the default (a self-made certificate proves nothing about who answers) and that the file or `VerifyPeer = false` is the loosening.
6. Item 9, minor fix: JSON in See Also was not spelled out. Spelled out.
7. Item 14, minor fixes: four Discussion paragraphs ran over 60 words. I split them into one idea each (listeners and ports; the request and the result; the certificate file and `VerifyPeer`; the DoQ failure). No claim changed apart from items 2 to 5.
8. Item 13: the closing pointer to `dns-resolve-names-over-tls-in-csharp` covers the nearby problem. The Discussion also says when `dns-over-quic` is the right choice. Pass.
9. Item 12: case ids and claims are specific enough to port from. Pass.
10. Note for the verifier, not a defect: verified.yml lists Windows only. Linux and macOS are still to come.

I changed no case.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4: removed the untestable sentence about `Curl.Api` before 0.4.0-preview.33.
2. Item 14: split one long paragraph.
