<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sigstore-verify-a-signed-download

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `Book/AI.md`, and a fresh `verify.py` run on Windows with the pins in `.rel/p33` (Surl 0.1.18, Curl 8.23.0): all 21 cases pass, including the one added below.

1. Item 4 (a claim with no case). The Discussion says `--sigstore-identity` "is compared exactly with the names in the certificate; there is no pattern", and no case tested it. Added the case `identity-is-not-a-pattern`: `--sigstore-identity "*@example.org"` against a certificate naming `release@example.org` fails with exit 60 and names the identity it looked for. It passes. No existing case was changed.
2. Item 9 (acronyms). JSON was not spelled out. Fixed: "one JavaScript Object Notation (JSON) file".
3. Item 14 (paragraph length). The paragraph on the time of the chain check ran to 69 words with two ideas: the rule and the recipe's proof of it. Fixed: split after "when the signature was logged."
4. Item 5 (saying only what the test proved). The usage-error paragraph said exit 2 comes "before any request"; the cases prove only that nothing is downloaded and no file is left. Fixed: "is a usage error, exit 2, and nothing is downloaded."
5. Item 8 and item 4 (another recipe's behaviour). The contrast with `--checksum`, which writes as the bytes arrive, is proved by that recipe's case `changed-file-kept-without-remove`, not by a case here. Fixed: the sentence now links `<<checksum-verify-a-download-against-its-digest>>`, so the claim points at where it is tested.

Left as they are, for the record:

- The order of checks ("the order `cosign verify-blob` does") and what `curl` does not check in the log entry (inclusion proof, signed timestamp, no built-in root) have no case; each is cited to `<<curl-adr-1101>>`, which item 5 accepts. A case per check-order step would need a bundle failing two checks at once; worth adding if the order ever matters to a reader.
- Lint reports `<<sigstore-verify-a-signed-download-in-csharp>>` and `<<sigstore-verify-a-signed-download-from-an-agent>>` as pointing at no recipe yet. They are the planned sibling recipes; the site shows them as to come. Not a fault in this recipe.
- Items 1, 2, 3, 6, 7, 10, 11, 12 and 13 pass: the Solution is the simplest full check (`--sigstore-issuer` is optional but the Discussion says why to give it), every option used is explained as it acts here, the voice is plain, and the Discussion names the checksum recipe for a publisher that prints a digest and does not sign.
