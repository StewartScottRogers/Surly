<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-check-a-mail-attachment

Verdict: accept

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml` and the generated blocks; `verify.py` with the pins in `.rel/p26/env.sh` (surl 0.1.16, Surl release v0.1.16; Curl release v0.4.0-preview.11, which reports curl 8.23.0) on windows: 7 of 7 cases pass after the fixes below. `lint.py` and `build.py --only` for this key are clean. Linux and macOS were not run.

## Findings

1. Fixed. The Discussion said a failed fetch ends the script with `curl`'s exit code, with no case. Added case `login-refused` (a missing case, added by this review): a wrong password for `ann@example.com` ends the script with exit `67` and nothing on standard output. Added `67` to `exit-codes`, and a sentence in the Discussion saying so and why `surl` refuses. The existing cases are unchanged.
2. Fixed. "An attachment that differs by one byte ... is caught" had no one-byte case. The sentence now claims only what `wrong-attachment` shows: an older report with the same file name is caught.
3. Fixed. Spelled out Portable Operating System Interface (POSIX), Uniform Resource Locator (URL) and unique identifier (UID) on first use.
4. Fixed. Multipurpose Internet Mail Extensions (MIME) had no citation of its own. Added `rfc2045`, already in the bibliography, to `references`, the Discussion and See Also.
5. Fixed by re-running. The earlier `verified.yml` and generated attributes recorded curl 8.22.0, the version of the MSYS (Git Bash toolchain) `curl` on this machine, not of the pinned program. The run with the pins sourced records curl 8.23.0. A verify run for this recipe without the pins sourced would test the wrong `curl`.
