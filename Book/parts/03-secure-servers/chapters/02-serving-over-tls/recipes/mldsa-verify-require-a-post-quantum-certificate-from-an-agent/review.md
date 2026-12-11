<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mldsa-verify-require-a-post-quantum-certificate-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), with `recipe.yml`, `recipe.adoc`, `program.cs` and `verified.yml` (verified 2026-12-11 on Windows, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0; all eight cases pass). `verify.py` was not re-run: the fixes below touch prose only, and `lint.py` reports no finding for this recipe after them.

1. Item 9, fixed. "HTTPS" was used in the Solution before being spelled out. It now reads "Hypertext Transfer Protocol Secure (HTTPS)".
2. Item 14, fixed. Two Discussion paragraphs ran past 60 words (62 and 65) and each held two ideas. The `classic.pem` paragraph is now split before "Without the option", and the `forged.pem` paragraph before "With `-k` and no `--mldsa-verify`".
3. Item 14, fixed. The `--ssl-no-revoke` paragraph (58 words) also covered `-sS` and the `openssl` version. The `openssl` sentence is now a paragraph of its own.
4. Item 8, fixed. "The `openssl` lines are the console recipe's" named a recipe without linking it. It now links `<<mldsa-verify-require-a-post-quantum-certificate>>`.
5. Items 4 and 5, partly fixed. "`curl` verifies an ML-DSA signature only against an issuer the server sent" has no case. It is ADR-1126's behaviour, so the sentence now cites `<<curl-adr-1126>>`. A case would be better: a chain of the ML-DSA leaf alone (`pq-leaf.pem`, which setup already makes), with `-k` and `--mldsa-verify`, showing what `curl` does when the issuer is missing. No case was added, because what it would print is unknown until it runs. This is left for the author's next revision and does not block acceptance.
6. Items 1, 2, 3, 6, 7, 10, 11, 12 and 13: no finding. The Solution fetches through the ML-DSA chain and nothing more. Every option used (`--cert`, `--key`, `--cacert`, `--mldsa-verify`, `--no-mldsa-verify`, `-k`, `--no-sessionid`, `--ssl-no-revoke`, `-sS`) is explained in the Discussion. The two Windows-only options are tied to the `system-tls-on-windows` case and ADR-0140, so they are not there only to make the test pass. The refusal is `curl`'s, and the recipe names both ways to loosen it (leave the option off, or add `--no-mldsa-verify`). The case ids and claims name the exact exit codes and messages. The last paragraph says when not to use the recipe and links to the RSA-chain recipe instead.
7. Note, no change. Only Windows has been verified. `recipe.yml` says so, and `system-tls-on-windows` is limited to Windows by `platforms`.
