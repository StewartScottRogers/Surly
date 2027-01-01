<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: checksum-verify-a-download-against-its-digest

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: "an error status or any other" in the `-f` paragraph claimed more than the `404` cases show. Now "an error status such as `404`".
