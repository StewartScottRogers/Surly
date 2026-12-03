<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-until-the-server-is-up

Verdict: send back

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc` and `verified.yml`, with the pins in `.rel/p22/env.sh` (Surl release v0.1.15, Curl release v0.4.0-preview.8, curl 8.22.0) on Windows, 2026-12-03: `lint.py` 0 findings; after the fixes below, `verify.py` reported `verified` on 3 runs of 3.

## Findings

1. **Send back: the solution has failed once, and its margin is small.** The lane's `verify.py` run at 05:19 on 2026-12-03 failed `solution`: exit 7, standard output `5`, nothing fetched. All five retries were spent before `curl` reached `surl`. Later runs in this review passed, and three runs of the script by hand each needed 3 of the 5 retries. With `surl` launched 2 seconds in and the last retry about 5 seconds in, `surl` has about 3 seconds to start listening. A slow first start is the likely cause, but it is not proven: `surl.log` from the failed run was not examined, and `start-late.sh` does not show it. A reader on a slow or busy machine would get the same failure.
   What would satisfy it:
   - Raise the solution to a budget well beyond a slow start, for example `--retry 30 --retry-delay 1`, and update the claim, `stdout-matches` (`^hello from surl\n([1-9]|[12][0-9]|30)\n$`), `stderr-contains` (`30 retries left.`) and the Discussion to match. This changes an existing case, so it is the author's to do.
   - Have `start-late.sh` copy `surl.log` to standard error when `curl` fails, so that a `surl` that never listened can be told from one that listened late.
   - Show repeated passing runs of `verify.py`, including the first run after a fresh fetch of the pinned programs.
2. Fixed, and a case added: the Discussion said that without `--retry-delay` `curl` doubles the wait after each retry, but no case here showed it. I added `delay-doubles` to `recipe.yml` (`--retry 2 --retry-connrefused` against a port where nothing listens: exit 7, 2 retries, `Retrying in 2 seconds. 1 retry left.`). It passes. It shows the first doubling, from one second to two, and no later one.
3. Fixed: POSIX was not spelled out. It now reads "POSIX (Portable Operating System Interface) shell, such as Git Bash on Windows".
4. Fixed: "In those cases `-s` keeps `curl` quiet" did not say which cases. It now names the checks against a port where nothing listens, and says they add `-sS`.
5. For the author while revising: the `gives-up` claim says the two retries are "a second apart", but its expectations check only the retry count, the exit code and the error. `-sS` hides the warning that states the delay. Either drop that phrase from the claim or add a case that asserts `Retrying in 1 second. 1 retry left.`

The rest of the rubric raised nothing: the Problem is in the reader's words, the Solution answers it, `retry-alone` and `no-retry` support what the Discussion says about a refused connection, and the recipe reads alone.
