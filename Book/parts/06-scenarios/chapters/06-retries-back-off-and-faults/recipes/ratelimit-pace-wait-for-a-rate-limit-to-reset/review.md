<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ratelimit-pace-wait-for-a-rate-limit-to-reset

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `Book/AI.md`, `recipe.yml`, `recipe.adoc` and `verified.yml` (all 11 cases pass, surl 0.1.18 and curl 8.23.0, Windows only, 2026-12-11); `lint.py` re-run after the fixes. verify.py was not re-run: no case or fixture changed.

1. Item 14 (fixed). Three Discussion paragraphs ran past 60 words: the one on how `--ratelimit-pace` holds an origin (71), the one on `-Z` and `--parallel-max 1` (61), and the one on why the API is `quota-server.py` (70). Each is split in two at its second idea; no words changed.
2. Item 9 (fixed). "URL" in the last Discussion paragraph was not spelled out; it now reads "Uniform Resource Locator (URL)".
3. Item 5 (fixed). "It never spreads requests over a window to be polite" claimed "never" from one case (`solution`, where the second request lands in window 1). Now "It does not spread requests ...", which is what the case shows.
4. Items 1 to 3, 6, 7, 11, 12 and 13: no finding. The Solution solves the stated Problem with one option; `-s` is explained as output hygiene, not a test crutch. Every option used (`-s`, `-f`, `-Z`, `--parallel-max`, `-D`, `-o`, `--no-ratelimit-pace`, `--extended-help`, surl's `--directory`) is explained as it acts here. The `429` refusal names `-f` as what makes it a failure and `--ratelimit-pace` as what avoids it. When-not-to-use points to `--retry` (http-retry-a-flaky-endpoint), `--rate` and `--limit-rate`. Case ids and claims are specific enough to port.
5. Note, no change. The fixture is the subject's server here, because surl 0.1.18 sends no RateLimit fields (Surl request of 2026-12-10, item 3); the recipe says so plainly and keeps surl to the `surl-sends-none` case. The two See Also links to the C# and agent recipes point at recipes not written yet (Backlog tasks 0452 and 0496); lint reports them as to come, as it does for the other recipes of this batch. The wait itself (about three seconds) is shown by the window number, not timed; the prose says "three seconds later" as a restatement of `t=3`, which is fair. Only Windows outputs have been run.
