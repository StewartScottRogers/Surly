<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-slow-down-one-path

Verdict: accept with fixes

Checked against `recipe.yml`, `recipe.adoc`, `verified.yml`, `Book/REVIEW.md`, and the pinned packages in `.rel/p23` (surl 0.1.16, curl 0.4.0-preview.8, reporting curl 8.22.0) on Windows: `verify.py` passed all 5 original cases, then all 6 with the added one; `lint.py` reports 0 findings. Linux and macOS were not run. `build.py` was not run, so the rendered page was not looked at.

## Findings

1. Fixed, case added: the Discussion says `path=/slow` limits the rule to `/slow` and what is under it, but no case requested `/slow` itself. Added `slow-itself` to `recipe.yml`: `/slow` is answered 404 after the five-second hold. No existing case was changed.
2. Checked by hand, no change: without `--parallel-immediate`, a `surl -v` log shows one request arriving from the two-transfer command, so the fast path never reaches the server. This agrees with the Discussion.
3. Checked by hand, no change: leaving out `stage=command` makes `surl` refuse to start (`option --fault: key path cannot be given at stage accept`, exit 2). The Discussion's explanation of `stage=command` is consistent with this, though no case covers the refusal.
4. For the verifier or author, not fixed: `/%73low/report.txt` (a percent-encoded `s`) is answered 200 with a 16-byte body at once, while `/slow/report.txt` is held. The fault rule appears to match the path as sent, while the file is found from the decoded path. `/Slow/report.txt` is also answered 200 at once on Windows. The Problem and the cases are unaffected, because they use the plain spelling, and the recipe claims nothing about other spellings. Whether the encoded spelling is a Surl fault needs a judgment; no task was opened and `Faults.yml` was not touched.
5. Earlier review replaced: it was a draft note against unreleased local builds. Its two points still hold: the `--parallel-immediate` behaviour is kept as a claim, and the timing cases use a 5-second hold against a 2-second limit.
