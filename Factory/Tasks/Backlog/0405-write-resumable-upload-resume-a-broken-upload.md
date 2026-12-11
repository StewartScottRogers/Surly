# Write the recipe resumable-upload-resume-a-broken-upload
key: write-resumable-upload-resume-a-broken-upload
kind: recipe
recipe: resumable-upload-resume-a-broken-upload
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `resumable-upload` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `resumable-upload-resume-a-broken-upload`). The surface is the console (surl and curl).

Title: Resuming an Upload after the Connection Breaks
Place: `Book/parts/02-working-servers/chapters/01-accepting-uploads-and-listing-folders/recipes/resumable-upload-resume-a-broken-upload/`
Task, from the reader's side: Large uploads to your server fail when the connection drops, and you want curl to resume from the server's offset with --resumable-upload instead of starting again.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold resumable-upload-resume-a-broken-upload` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `resumable-upload` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py resumable-upload-resume-a-broken-upload` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py resumable-upload-resume-a-broken-upload` and `build.py --only resumable-upload-resume-a-broken-upload` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 00:57 lane-2: started as author
- 2026-12-11 01:05 planner: the runner (factory.py) died at 00:59:39, the second this task's upload-server.py started, most likely killed by a broad process kill; the agent and its server were stopped, its half-written folder and .tmp-ru/ removed, the plan row set back to planned, and the task returned to Backlog.
