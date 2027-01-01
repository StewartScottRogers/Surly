<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: code-generation-turn-a-command-into-csharp

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: "A `Left out` comment names each one your command used" was not true: the top comment is the same whatever was used, and only some options add one above the request. Reworded, and added case `fail-says-so`.
2. Fixed: "Up to 1 mebibyte" had no case. Removed the figure; added the `-T -` cases, where the program throws and sends nothing.
3. Fixed: Item 7: named `--allow-anonymous` and `--allow-plaintext-auth` as what gets past the two refusals, with cases.
4. Fixed: Added a case for `--powershell -`, tightened the top-comment check, added `kill %1`, split long paragraphs.
