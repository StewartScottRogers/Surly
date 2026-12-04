<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-recover-when-a-port-is-taken
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc and verified.yml; after the fixes below, `lint.py` reported 0 findings and `verify.py` with the `.rel/p23` pinned programs (surl 0.1.16) passed on windows, 2026-12-03.

## Findings
1. Fixed (recipe.yml, `start-surl.sh`): `listening.txt` is emptied by the redirect of a background command, so the first `grep` could read a `Listening on` line left by an earlier run in the same folder. Added `: > listening.txt` before `surl` starts. No case was changed or added; no case reproduces this race.
2. Fixed (recipe.adoc): removed "and a fetch in that moment fails with exit `7`" from the Discussion. No case proves it. It was seen once, in Continuous Integration (CI) on Linux (run 45018591547), as the earlier review recorded.
3. Fixed (recipe.adoc): "within five seconds" and "within five more" are now "after fifty checks a tenth of a second apart" and "after fifty more". The script counts checks, not elapsed time.
4. Fixed (recipe.adoc): spelled out Portable Operating System Interface (POSIX) and Uniform Resource Locator (URL) on first use.
5. Left: `verify.py` does not rewrite `start-surl.sh`, `run.sh` or `run.ps1`. They need `build.py`, not run in this review, to pick up fix 1.
6. Left, for the mechanic: `verified.yml` records only the surl version, though the script's fetches use `curl`.
7. Left: this run covers windows only. The `Address already in use` text on Linux and macOS was not checked here.
