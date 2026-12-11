<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sigstore-verify-a-signed-download-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `fetch-signed.cs`, the generated claims table and `verified.yml` (status `verified`, all five cases pass on Windows, 2026-12-11, `curl-mcp` 0.4.0.0, `surl-mcp` 0.1.18, `ModelContextProtocol.Core` 2.4.0), and the console twin `sigstore-verify-a-signed-download` for the cases the Discussion points to. `verify.py` was not re-run; the record is from today and the cases are unchanged. No case was changed or added.

1. Fitness (items 1 to 3, 11): passes. The Problem is the reader's, one sentence, and names `curl-mcp` and Sigstore, enough for a machine to pick it from the index. The `solution` case keeps the release only on exit 0. `-fsS` is explained and is not there only for the test.
2. Truth, item 5, fixed: "`--sigstore-bundle` without both `--sigstore-identity` and `--sigstore-root` is a usage error" claimed more than `no-root-refused` tests (root missing only). Rewritten to say what the case shows, and to point at the console twin's `bundle-needs-identity-and-root` for the missing identity.
3. Truth, item 5, fixed: "Every failed check is `exitCode` 60" and "A refused body is never written" rested on two checks here. Now "A failed check ..." with a sentence pointing at the console twin for the other checks, and "is not written".
4. Truth, item 6, fixed: `--sigstore-identity` and `--sigstore-issuer` were not named with what they do here. The check paragraph now says the certificate's identity is checked against `--sigstore-identity` and its OpenID Connect issuer against `--sigstore-issuer`.
5. Reader, item 14, fixed: four Discussion paragraphs ran past 60 words (the bundle, the failed-check, the refused-body and the trust paragraphs). Each is split at its second idea. Also fixed: the JSON answer's fields were listed as if `exitCode` had `content` (now `exitCode`; `standardOutput` and `standardError`, each with its `content`; and `failure`), and one straight apostrophe made `{apos}` like the rest.
6. Note, not fixed: `lint.py` passes after the fixes, with one warning here: See Also's `<<sigstore-verify-a-signed-download-in-csharp>>` points at a recipe not written yet. The site shows it as to come; it needs nothing until that recipe lands.

Items 4, 7, 8, 9, 10, 12 and 13 pass: every other claim is a case here or cites `curl-adr-1101`, `sigstore-bundle` or the console twin by case id; the refusals are `curl`'s and say why; acronyms (AI, MCP, SDK, JSON, SHA-256, TLS) are spelled out; the voice is plain; the case ids and claims are specific; and the Discussion names `checksum-verify-a-download-against-its-digest-from-an-agent` for a publisher that prints a digest and does not sign.
