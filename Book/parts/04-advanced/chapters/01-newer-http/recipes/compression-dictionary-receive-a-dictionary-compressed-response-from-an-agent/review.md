<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: The two scripts differ by two characters, not one.
2. Fixed: The `https`-only statement had no case. Added scenario `http` and case `nothing-over-http`.
3. Fixed: Spelled out HTTP; added `--http1.1` to `curl-options`.
