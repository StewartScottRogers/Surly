<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mldsa-verify-require-a-post-quantum-certificate-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, `recipe.yml`, `recipe.adoc`, `program.cs` and `verified.yml` (all cases for Windows pass, 2026-12-11; I did not re-run verify). No cases were changed or added.

1. Fitness (items 1 to 3, 11, 12): the Solution solves the Problem as stated, with the simplest option set; `NoRevoke` and `SessionIdCache = false` are there for Windows and are explained. Case ids and claims are specific enough to port. No finding.
2. Fixed (item 14): five Discussion paragraphs ran past 60 words (the `ExtensionOptions` one, the `forged` one, the macOS one, the `SessionIdCache` one and the setup-lines one). Each is split in two at a sentence boundary; no wording changed.
3. Open (item 4): the last-but-one Discussion paragraph says `--no-mldsa-verify` is unknown to `Curl.Api` 0.4.0-preview.19 and fails with `option --no-mldsa-verify: is unknown`. No case shows it. Add a case (`program.cs` would need a third check value) or drop the paragraph.
4. Open (items 4, 5): "verifies every ML-DSA signature in the chain" and "never one the client already trusts" are cited to `curl-adr-1126`, but the cases test only certificate 0. A forged-intermediate case would support "every".
5. Open (item 4): "It runs after the usual chain check, so it can only add a refusal" has no case that shows the order; `insecure-still-checks` shows only that it runs with `VerifyPeer` off. The macOS case shows the usual check can refuse first.
6. Open (item 4): "the same failure as `curl` exit `60`" has no case or citation in this recipe.
7. Open (item 6): `SslOptions.NoRevoke` is explained but is not in `api-types`, and no case shows the Windows revocation behaviour it is claimed to avoid.
8. Nit (item 1): the Solution is two sentences where the method asks for one.
9. Status: `verified.yml` records Windows only; Linux and macOS are not yet recorded, so the recipe is not `published` until they are.
