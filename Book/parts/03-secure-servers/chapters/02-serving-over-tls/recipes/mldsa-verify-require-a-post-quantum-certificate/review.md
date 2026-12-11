<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mldsa-verify-require-a-post-quantum-certificate

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `recipe.yml`, `recipe.adoc` and `verified.yml`; `lint.py` (no finding for this recipe) and `verify.py mldsa-verify-require-a-post-quantum-certificate` run on Windows with the pins in `.rel/p33` (Surl 0.1.18, Curl 0.4.0-preview.17): verified, all 10 cases pass. A separate probe, with a server and chain of the reviewer's own, checked whether `--ssl-no-revoke` is needed.

1. Item 4 (case added). The Discussion says `--ssl-no-revoke` is there because Windows' TLS library wants a revocation check, but no case showed it, so it could have been an option kept only to make the test pass (item 3). The probe showed it is needed even with `--no-sessionid`: without it, `curl: (60) schannel: the revocation status is unknown`. The reviewer added case `revocation-check-on-windows` (Windows only, exit 60), marked as added in `recipe.yml`; it passes. No existing case was changed.
2. Item 4 (fixed). "and nothing of the file is written" had no case: the refusal cases match only the start of the output. The clause is removed.
3. Item 9 (fixed). FIPS, RFC and RSA were not spelled out. Now "Federal Information Processing Standard (FIPS) 204", "Request for Comments (RFC) 9881" and "Rivest-Shamir-Adleman (RSA)" on first use.
4. Item 14 (fixed). Three paragraphs ran past 60 words: the one on the intermediate, the one on the forged leaf, and the one on `--no-sessionid`. Each is split into two, one idea each, with no wording changed.
5. Item 5 (note, no change). "verifies every ML-DSA signature in the chain the server sent" is shown by the cases for one signature only (certificate 0; the intermediate's signature is RSA). The "every" rests on the citation of Curl ADR-1126, which the rubric allows. A chain with two ML-DSA signatures, one of them forged above the leaf, would prove it directly; worth adding when the recipe is next revised.
6. Note, no change. `verified.yml` covers Windows only, as the header of `recipe.yml` says. Linux and macOS have not been run; the two Windows-only cases are marked as such.

Items 1, 2, 3 (after finding 1), 6, 7, 8, 10, 11, 12 and 13 pass: the Solution is the one command the Problem asks for; every option is explained as it acts here; the refusal is explained and `--no-mldsa-verify` is named as the way off; the recipe stands alone; the voice is dry; the case ids and claims are specific enough to port; and the last paragraph says when not to use it and links `https-serve-a-certificate-chain`.
