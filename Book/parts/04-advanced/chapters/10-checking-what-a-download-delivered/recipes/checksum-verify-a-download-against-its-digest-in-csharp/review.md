<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: checksum-verify-a-download-against-its-digest-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, install-download.cs and verified.yml (all five cases pass, Windows, 2026-12-11, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19). I did not re-run verify.py; the verified.yml is current with the pins.

1. Fitness (1 to 3): the Problem, Solution and program match; the simplest route is one `checksum` extension option plus a part-file rename. Nothing is there only to pass the test. No change.
2. Minor fix, item 4: the Discussion said a digest "or of the wrong length for it" is refused with code 2. Only a digest with no algorithm has a case. I removed the wrong-length clause. If the author wants it, add a case (for example a `sha256:` digest that is too short); I did not, because the program would need a new argument.
3. Minor fix, item 14: five Discussion paragraphs ran over 60 words. I split them (the `Files` store and `PutAsync`; the case-insensitive option value and the algorithm list; the 404 mismatch sentence and the exception detail; the part-file mechanics and the refused-download outcome). No wording changed otherwise.
4. Item 4, left as is: "`curl` writes the bytes as they arrive and compares the digest when the transfer ends" has no case of its own. It is cited to ADR-1096 and the Discussion says the case does not show the body is readable early, so it is not a guess. Acceptable.
5. Item 4, for the author: the `no-algorithm-refused` claim says "before any transfer", which the test does not observe (no server-side request count). The claim is in a case I may not change; consider rewording it to "refused with code 2" or asserting a request count.
6. Items 5 to 7: the options and types used are all explained for this use. The refusals (61 mismatch, 2 bad form, 404 as mismatch) each have a case. There is no loosening option for a mismatch, which is the point; no change.
7. Items 8 to 10: readable alone; HTTPS, SHA-256 and the algorithm family are spelled out on first use; the voice is plain with no exclamation marks, "simply" or "just".
8. Item 13: names the console and agent variants in See Also and sends readers who need a digest `checksum` does not take to the `IncrementalHash` recipe. Adequate.
9. Items 11 and 12: the one-sentence Problem and the case claims, with exact exit codes, messages and digests, are enough for a port to implement from.
