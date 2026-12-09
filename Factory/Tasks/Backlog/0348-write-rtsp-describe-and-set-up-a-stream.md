# Write the recipe rtsp-describe-and-set-up-a-stream
key: write-rtsp-describe-and-set-up-a-stream
kind: recipe
recipe: rtsp-describe-and-set-up-a-stream
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `rtsp` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `rtsp-describe-and-set-up-a-stream`). The surface is the console (surl and curl).

Title: Describing and Setting Up an RTSP Stream
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/rtsp-describe-and-set-up-a-stream/`
Task, from the reader's side: You test a media client that speaks RTSP; you want a surl server to answer OPTIONS, DESCRIBE and SETUP for a stream, and curl to send each request in order.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold rtsp-describe-and-set-up-a-stream` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `rtsp` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py rtsp-describe-and-set-up-a-stream` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py rtsp-describe-and-set-up-a-stream` and `build.py --only rtsp-describe-and-set-up-a-stream` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
