<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-wait-as-long-as-retry-after-says

Verdict: accept with fixes

Checked against: the Book/REVIEW.md rubric (items 1 to 14); `recipe.yml`, `recipe.adoc`, `verified.yml` and the generated Solution and claims blocks; `verify.py` (verified, Windows only) and `lint.py` (0 findings) with the `.rel/p36` pins (surl 0.1.18, curl 8.23.0 port), run after the fixes; a few extra runs of the pinned curl against the stand-in; Curl's ADR-0094.

## Fixed by the reviewer

1. The Solution's `--retry-max-time 10` was not explained; the Discussion only discussed 5 (item 6). Added one sentence after the description of `--retry 3`.
2. "`-s` drops both, and `-S` puts error messages back" described `-s` alone, which no case uses (items 4 and 6). Reworded to what `-sS` does in the claims.
3. The paragraph about `Retry-After` dates was over 60 words (item 14). Split in two.
4. The Problem says "never longer than you can afford", but nothing in the Solution bounds a transfer that hangs (items 1 and 13). Added a sentence: such a server needs `-m` as well, with a pointer to `http-give-up-within-a-time-budget`.
5. "To stop the two servers": the Solution starts only the stand-in, so `kill %2` fails for a reader who stopped there. Reworded to say when `%2` applies.

No cases were changed or added.

## Open, outside this recipe

6. The generated sentence under the Solution reads "`surl` prints that it is listening, then `curl` prints what it got". This Solution starts `busy-server.py`, not `surl`, and the stand-in prints nothing. The sentence comes from `Book/build/build.py` (the `said =` line), which assumes any server is `surl`. A factory (mechanic) task would satisfy it: name `surl` only when a Solution server is `surl`. Fix it before the recipe is published.

## For the author

7. The Solution has no `-f`, so when `curl` gives up because the wait is too long it exits 0. The Discussion says so and tells scripts to use `-f`. It does not block acceptance: the cases are fixed, and an extra run showed the Solution with `-f` added still retries and gets the file.
8. `verified.yml` records Windows only, so the recipe is `partial` under ADR-0030 until Linux and macOS have run it.
