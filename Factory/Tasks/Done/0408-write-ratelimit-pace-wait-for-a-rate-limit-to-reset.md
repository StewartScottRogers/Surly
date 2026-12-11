# Write the recipe ratelimit-pace-wait-for-a-rate-limit-to-reset
key: write-ratelimit-pace-wait-for-a-rate-limit-to-reset
kind: recipe
recipe: ratelimit-pace-wait-for-a-rate-limit-to-reset
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ratelimit-pace` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ratelimit-pace-wait-for-a-rate-limit-to-reset`). The surface is the console (surl and curl).

Title: Pacing Requests by the Server's RateLimit Fields
Place: `Book/parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ratelimit-pace-wait-for-a-rate-limit-to-reset/`
Task, from the reader's side: Your API sends RateLimit fields, and you want curl to wait until the quota resets before the next or a parallel request with --ratelimit-pace, rather than be refused with 429.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ratelimit-pace-wait-for-a-rate-limit-to-reset` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ratelimit-pace` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ratelimit-pace-wait-for-a-rate-limit-to-reset` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ratelimit-pace-wait-for-a-rate-limit-to-reset` and `build.py --only ratelimit-pace-wait-for-a-rate-limit-to-reset` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 01:31 lane-2: started as author
- 2026-12-11 lane-2 (author): wrote the recipe. Scaffolded with plan.py (plan row now `drafted`). Surl v0.1.18 has no RateLimit server and no option to add response fields, so the API is `quota-server.py`, a Python standard-library stand-in fixture (2 requests per 3 s window, per query string, 429 past it, RateLimit-Policy and RateLimit on every answer; `/no-t` omits `t`); surl serves a page in one case. verify.py ratelimit-pace-wait-for-a-rate-limit-to-reset against .rel/p33 (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 11 cases, all pass. lint.py: exit 0, two findings, both forward references to the planned C# and agent twins (allowed). build.py --only: clean. Curl does what ADR-1106 says; no Curl fault, no question parked. Surl request: item 3 (extra response fields) already covered RateLimit; this recipe added to its row rather than a new row. Bibliography: added `curl-adr-1106`. Defaults taken: tier, chapter and title as planned; `protocols: [ratelimit-pace]`; schema 1; the hold over `--retry` attempts (ADR-1106) left out of the prose, having no case (a claim with no case is not written); -Z output order is not fixed, so that case matches the three lines in any order. Inbox line written for the author's accept.
- 2026-12-11 01:35 lane-2: verify ratelimit-pace-wait-for-a-rate-limit-to-reset: exit 0: ratelimit-pace-wait-for-a-rate-limit-to-reset: verified
- 2026-12-11 01:35 lane-2: review of ratelimit-pace-wait-for-a-rate-limit-to-reset: a separate reviewer run started
- 2026-12-11 01:36 lane-2: review of ratelimit-pace-wait-for-a-rate-limit-to-reset: the reviewer run ended after 1 min, exit 0
- 2026-12-11 01:36 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 01:36 lane-2: verify ratelimit-pace-wait-for-a-rate-limit-to-reset: exit 0: ratelimit-pace-wait-for-a-rate-limit-to-reset: verified
- 2026-12-11 01:36 lane-2: gates passed; done
