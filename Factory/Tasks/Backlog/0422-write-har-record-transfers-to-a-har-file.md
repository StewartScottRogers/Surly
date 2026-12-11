# Write the recipe har-record-transfers-to-a-har-file
key: write-har-record-transfers-to-a-har-file
kind: recipe
recipe: har-record-transfers-to-a-har-file
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `har` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `har-record-transfers-to-a-har-file`). The surface is the console (surl and curl).

Title: Recording Transfers to a HAR File
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/har-record-transfers-to-a-har-file/`
Task, from the reader's side: You want to open curl's requests in a browser's network panel or a HAR viewer, and record them with headers, bodies and timings to a HAR file with --har.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold har-record-transfers-to-a-har-file` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `har` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py har-record-transfers-to-a-har-file` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py har-record-transfers-to-a-har-file` and `build.py --only har-record-transfers-to-a-har-file` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
