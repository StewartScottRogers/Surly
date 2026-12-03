# Review http-retry-until-the-server-is-up
key: review-http-retry-until-the-server-is-up
kind: review
recipe: http-retry-until-the-server-is-up
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 05:17 lane-1: started as reviewer
- 2026-12-03 05:19 lane-1: verify http-retry-until-the-server-is-up: exit 1:   case solution: exit 7, expected 0; stdout '5\n' does not match /^hello from surl\n[1-5]\n$/
- 2026-12-03 05:30 lane-1: review of http-retry-until-the-server-is-up: a separate reviewer run started
- 2026-12-03 05:59 lane-1: review of http-retry-until-the-server-is-up: the reviewer run ended after 29 min, exit 0
- 2026-12-03 05:59 lane-1: failed: gate review_accepted: Book/parts/01-foundations/chapters/08-finding-out-why-a-fetch-failed/recipes/http-retry-until-the-server-is-up/review.md: verdict is 'send back', not accept. Findings: Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc` and `verified.yml`, with the pins in `.rel/p22/env.sh` (Surl release v0.1.15, Curl release v0.4.0-preview.8, curl 8.22.0) on Windows, 2026-12-03: `lint.py` 0 findings; after the fixes below, `verify.py` reported `verified` on 3 runs of 3.  ## Findings  1. **Send back: the solution has failed once, and its margin is small.** The lane's `verify.py` run at 05:19 on 2026-12-03 failed `solution`: exit 7, standard output `5`, nothing fetched. All five retries were spent before `curl` reached `surl`. Later runs in this review passed, and three runs of the script by hand each needed 3 of the 5 retries. With `surl` launched 2 seconds in and the last retry about 5 seconds in, `surl` has about 3 seconds to start listening. A slow first start is the likely cause, but it is not proven: `surl.log` from the failed run was not examined, and `start-late.sh` does not show it. A reader on a slow or busy machine would get the same failure.    What would satisfy it:    - Raise the solution to a budget well beyond a slow start, for example `--retry 30 --retry-delay 1`, and update the claim, `stdout-matches` (`^hello from surl\n([1-9]|[12][0-9
- 2026-12-03 05:59 lane-1: started as reviewer
- 2026-12-03 06:01 lane-1: verify http-retry-until-the-server-is-up: exit 1:   case solution: exit 7, expected 0; stdout '5\n' does not match /^hello from surl\n[1-5]\n$/
- 2026-12-03 06:10 lane-1: failed: gate python3 Book/build/build.py: python3 Book/build/build.py  
- 2026-12-03 06:10 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-03 mechanic (interactive, 0008): unparked. Its review is done (send back); the second try was the runner's error, now fixed: a review task's send-back becomes a revision task, here 0224-revise-http-retry-until-the-server-is-up.md. The build failure at 06:10 came as memory ran out and the shift was stopped.
