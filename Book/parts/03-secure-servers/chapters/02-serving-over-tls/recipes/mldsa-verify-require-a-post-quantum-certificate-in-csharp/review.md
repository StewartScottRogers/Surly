<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mldsa-verify-require-a-post-quantum-certificate-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, `recipe.yml`, `recipe.adoc`, `program.cs` and `verified.yml` (all nine cases pass on Windows, 2026-12-11; I did not re-run verify). No cases were changed or added.

1. Fitness (items 1 to 3, 11, 12): the Solution does what the Problem says, with the simplest option set. `NoRevoke` and `SessionIdCache = false` are there for Windows and are explained. Case ids and claims are specific enough to port. No finding.
2. Fixed (item 9): the Problem used "RSA" before it was spelled out. The Problem now spells out Rivest-Shamir-Adleman (RSA); the later paragraph says "RSA".
3. Fixed (item 14): two Discussion paragraphs ran past 60 words (the `forged` paragraph and the `SessionIdCache` paragraph). Each is split in two.
4. Fixed (items 4, 5): removed "Its other effect, no reuse of a TLS session, costs nothing for one request." It had no case and no citation.
5. Open, for the author (item 4): "verifies every ML-DSA signature in the chain" is cited to `curl-adr-1126` but only certificate 0 (the leaf) is tested. A case with a forged intermediate would support "every". Until then, treat the word as the ADR's.
6. Open (item 4): "the same failure as `curl` exit `60`" and "the check verifies only against an issuer the server sent, never one the client already trusts" have no case. The second is cited; the first is not.
7. Open (item 6): `SslOptions.NoRevoke` is explained but missing from `api-types` in `recipe.yml`. I left it because `api-types` may be linted against the code.
8. Status: verified on Windows only; Linux and macOS are not yet recorded in `verified.yml`. The recipe is not `published` until they are.
