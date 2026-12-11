<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: checksum-verify-a-download-against-its-digest

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, reading `recipe.yml`, `recipe.adoc` and `verified.yml`, and re-running `python3 Book/build/verify.py checksum-verify-a-download-against-its-digest` on Windows with the p33 pins (Surl 0.1.18, Curl 0.4.0-preview.17, `curl` 8.23.0): verified, 15 of 15 cases pass, the added one included.

1. **Truth (4, 12): added a missing case.** The Discussion says a digest without its algorithm, or one of the wrong length, is a usage error and "the message lists the algorithms". `wrong-length-refused` checks only the prefix `--checksum expects <alg>:<hex>`, so the list was proved for the bare digest only. I added the case `wrong-length-names-algorithms`, which runs the same command and expects exit 2 and the full message naming all seven algorithms. Before adding it, I ran the pinned `curl` directly and it printed that message. The existing cases are unchanged.
2. **Reader (9): fixed.** The Problem used "SHA-256" before the Discussion spelled out Secure Hash Algorithm. It now reads "a published SHA-256 (Secure Hash Algorithm, 256-bit) digest".
3. **When, and how long (14): fixed.** Three Discussion paragraphs ran to about 100 words each. I split them, without changing any words, into: the option's syntax / the algorithms and case-insensitivity / the usage error; why the bytes are already written / what happens without `--remove-on-error` and without `-o` / what `--remove-on-error` does and its overwrite hazard; and where a trustworthy digest comes from / when to use another recipe.
4. **Reader (8), for the author's notice, no change.** `lint.py` reports four links whose targets are not written yet: `<<sigstore-verify-a-signed-download>>` (twice), `<<…-in-csharp>>` and `<<…-from-an-agent>>`. All are in `editorial/plan.yml` as planned recipes in this chapter, and `site.py` shows them as "to come" (commit 13be021f). These are pointers, not prerequisites, so the recipe still reads on its own.
5. **Fitness (1 to 3), Truth (5 to 7), Machine (11), When (13): pass.**
   - The Solution is the minimum the Problem needs. `-fsS` and `-o` are each justified in the prose with a case. `--remove-on-error` is the Problem's "not kept" and has a case.
   - The overwrite hazard (`good-copy-overwritten`, `good-copy-gone`) and the stdout leak (`changed-file-to-stdout`) are proved, not asserted.
   - The paragraph on where a trustworthy digest comes from is advice, not a tested claim, and makes no "always" or "never" claim.
   - Item 13: the Discussion names `http-verify-a-download-checksum` (separate step) and `sigstore-verify-a-signed-download` (signatures) as the alternatives.
   - The voice is plain, with no exclamation marks, "simply" or "just".
