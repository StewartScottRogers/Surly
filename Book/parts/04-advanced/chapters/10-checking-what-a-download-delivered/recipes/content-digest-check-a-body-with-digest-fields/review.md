<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: content-digest-check-a-body-with-digest-fields

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: "Any of the `-d` options" had one option tested. Now names `--data-binary` and `-d`, with case `data-option`.
2. Fixed: "The later of the two winning" was tested one way round. Added case `option-after-no-form`.
3. Fixed: "Stop both servers with `kill %1 %2`" was wrong: the Solution starts one server. Now `kill %1`.
