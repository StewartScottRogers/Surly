<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mldsa-verify-require-a-post-quantum-certificate

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `recipe.yml`, `recipe.adoc` and `verified.yml`; `lint.py` shows no finding for this recipe, and `verify.py mldsa-verify-require-a-post-quantum-certificate` was re-run on Windows with the pins in `.rel/p34` and reports verified (12 cases, Windows only).

1. Item 14 (fixed). Two Discussion paragraphs ran past 60 words: the forged-leaf paragraph (81 words) and the macOS paragraph (68). Each is split in two, one idea each; the Linux and macOS half now begins "There `curl` does not take the intermediate". No claim was changed.
2. Item 4 (fixed). "costs nothing for one request", said of the lost TLS session reuse, had no case and no citation. It is now "Its other effect is that `curl` does not reuse a TLS session.", which restates the cited ADR.
3. Item 5 (note, no change). "verifies every ML-DSA signature in the chain" and "never one it finds in `--cacert`" rest on the citation of Curl ADR-1126, which the rubric allows, but no case shows more than one ML-DSA signature checked, or a `--cacert` issuer being ignored. A chain with a forged ML-DSA signature above the leaf, and a case with the ML-DSA intermediate only in `--cacert`, would prove both; worth adding at the next revision.
4. Item 5 (note, no change). "whose TLS library wants a revocation check once there is a chain" is wider than case `revocation-check-on-windows`, which shows only the refusal with these certificates. The sentence is cautious enough to stand.
5. Note, no change. `verified.yml` covers Windows only, as the header of `recipe.yml` says. The Linux and macOS cases (`forged-issuer-not-found-on-linux-and-macos`, `solution-refused-on-macos`) are skipped here, and the solution is not shown to pass on macOS by design.

Items 1, 2, 3, 6 to 13 pass: the Solution is the one command the Problem asks for, in the reader's words; each option is explained as it acts here (`--no-sessionid` and `--ssl-no-revoke` each have a case showing why); the refusals are explained and `--no-mldsa-verify` is the way off; acronyms are spelled out on first use; the voice is dry with no exclamation marks, "simply" or "just"; case ids and claims are specific enough to port; and the last paragraph says when this is the wrong recipe and links `https-serve-a-certificate-chain`.
