<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: compression-dictionary-receive-a-dictionary-compressed-response

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: The two scripts differ by two characters, not one.
2. Fixed: "Over plain `http`, `curl` stores no dictionary" had no case. Added a `plain` server and the cases `offered-over-http` and `nothing-stored-over-http`. "As anywhere else" became "on loopback too".
3. Fixed: `dcb`/`dcz` explained at first use; the wrong-hash failure is proved for `dcb` only and now says so; "every later" became "a later"; added `kill %1`.
