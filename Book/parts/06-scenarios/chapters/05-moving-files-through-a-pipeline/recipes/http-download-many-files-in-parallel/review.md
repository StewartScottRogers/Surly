<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-download-many-files-in-parallel

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), Book/AI.md, recipe.yml, recipe.adoc and verified.yml (verified, all six cases pass on windows, surl 0.1.16, curl 8.23.0). Did not re-run verify.py; the prose edits below do not touch any case.

1. Fixed (item 1): the Solution sentence said the fetch ran "never more than eight at a time", but the command uses `--parallel-max 6`. It now says six, below the limit.
2. Fixed (item 4): the Discussion said the default for `--max-connections-per-address` is 100. No case shows it. Removed.
3. Fixed (items 4, 5): the Discussion said "One run on macOS met a `503`" at a cap of eight, and gave a cause for it. No case checks it, and AI.md keeps uncheckable claims out of the Discussion. Replaced with a statement that no case tests a cap of eight and the margin of two is a precaution.
4. Not changed (item 4, nit): "holds every request 300 milliseconds", "answers it at once" and "a body that repeats that status" are not asserted by any case; the cases prove only the 24-byte body and the 503. Add cases (or an `exit`/`stdout` check on the body text) if the author wants these kept as claims. Likewise "in the order they end" for `-w` output has no case.
5. Not changed (item 12, nit): the solution case claim says "no more than six at a time", but the test cannot observe concurrency; it proves only fifty 200s of 100000 bytes. A port should treat the cap as an input, not as something the test checks.
6. Fitness (items 1 to 3), reader (8 to 10), machine (11): the Problem is the reader's and findable; the solution is the simplest the two programs offer, and the `--fault` delay is explained as what makes the limit reachable, not decoration. Acronyms (POSIX, URLs) are spelled out; no banned words or exclamation marks; the server's refusal and the loosening option are named. The `-f` and `--retry` cases cover the failure modes.
