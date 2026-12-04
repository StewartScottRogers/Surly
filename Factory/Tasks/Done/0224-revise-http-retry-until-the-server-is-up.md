# Revise http-retry-until-the-server-is-up as its review asks
key: revise-http-retry-until-the-server-is-up-2026-12-03
kind: revision
recipe: http-retry-until-the-server-is-up
depends: []
status: done
## Why
The review in 0012-review-http-retry-until-the-server-is-up.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/01-foundations/chapters/08-finding-out-why-a-fetch-failed/recipes/http-retry-until-the-server-is-up/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-03 runner: written from 0012-review-http-retry-until-the-server-is-up.md's send-back.
- 2026-12-03 18:46 lane-1: started as author
- 2026-12-03 lane-1 (author): finding 1: solution raised to `--retry 30 --retry-delay 1` (claim, regex, stderr text, Discussion; case timeout 150 s); `start-late.sh` now copies `surl.log` to standard error when curl fails, with new case `failure-shows-log` (`-f -r 100-`, exit 22, log shows `Listening on`). The cause of the 05:19 failure is still unproven.
- 2026-12-03 lane-1: finding 5: dropped "a second apart" from `gives-up`; new case `delay-stays` asserts `Retrying in 1 second. 1 retry left.` Findings 2-4 were already fixed by the reviewer.
- 2026-12-03 lane-1: gates with .rel/p23 (Surl v0.1.16, Curl v0.4.0-preview.8), Windows: lint 0 findings; verify verified on 5 runs of 5, again on the first run after a fresh fetch_pins.py fetch (temporary folder, removed afterwards; log .rel/fetch-p23-fresh-0224.log), and once more at the end; build.py --only clean. review.md left to the review lane.
- 2026-12-03 lane-1: default taken: "A claim with no source" (each new claim about retry delay and the log has a case). No other default; nothing added to the inbox.
- 2026-12-03 lane-1: mistake: an edit script failed and the chained command went on to run verify.py with no key and without the pinned environment (upstream curl on PATH). I stopped it after about 10 minutes; it had rewritten 72 verified.yml files (uncommitted, local). Re-verified those 72 with .rel/p23: 72 of 72 verified (log .rel/reverify-0224.log). Their earlier contents were not kept. Factory/Program-Tasks.yml is unchanged.
- 2026-12-03 19:04 lane-1: verify http-retry-until-the-server-is-up: exit 0: http-retry-until-the-server-is-up: verified
- 2026-12-03 19:04 lane-1: review of http-retry-until-the-server-is-up: a separate reviewer run started
- 2026-12-03 19:06 lane-1: review of http-retry-until-the-server-is-up: the reviewer run ended after 2 min, exit 0
- 2026-12-03 19:06 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 19:07 lane-1: verify http-retry-until-the-server-is-up: exit 0: http-retry-until-the-server-is-up: verified
- 2026-12-03 19:07 lane-1: gates passed; done
