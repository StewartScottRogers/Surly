<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: checksum-verify-a-download-against-its-digest-in-csharp

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: "Without the option a 404 is an ordinary `CurlResponse`" had no case. Added scenario `missing-unchecked` and case `missing-file-unchecked`.
2. Fixed: "Refused before any transfer" is not observed by any case. Dropped from the claim and the prose.
3. Fixed: Removed the sentence that talked about what "the case does not show"; kept the advice.
