<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: code-generation-turn-a-command-into-csharp-from-an-agent

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: `--allow-anonymous`, the `--digest` login with no login in the code, and "`-s` would hide it" had no case here. Added `post-allow-anonymous`, `digest-login-left-out` and `missing-folder-silent`.
2. Fixed: "Every HTTP method other than `GET` and `HEAD` needs a login" was wider than the test. Now speaks of the `POST`.
3. Fixed: The `-` refusal is proved for `--csharp` only; the sentence now says so.
