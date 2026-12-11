# Write the recipe oblivious-doh-hide-lookups-from-the-resolver
key: write-oblivious-doh-hide-lookups-from-the-resolver
kind: recipe
recipe: oblivious-doh-hide-lookups-from-the-resolver
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `oblivious-doh` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `oblivious-doh-hide-lookups-from-the-resolver`). The surface is the console (surl and curl).

Title: Looking Up Names over Oblivious DoH
Place: `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/oblivious-doh-hide-lookups-from-the-resolver/`
Task, from the reader's side: You want neither your DNS resolver nor the network to see both who you are and what you look up, and curl to resolve over Oblivious DoH through a proxy and a target with --odoh-proxy and --odoh-target.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold oblivious-doh-hide-lookups-from-the-resolver` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `oblivious-doh` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py oblivious-doh-hide-lookups-from-the-resolver` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py oblivious-doh-hide-lookups-from-the-resolver` and `build.py --only oblivious-doh-hide-lookups-from-the-resolver` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
