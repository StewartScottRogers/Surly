# Write the recipe rtsp-describe-and-set-up-a-stream-in-csharp
key: write-rtsp-describe-and-set-up-a-stream-in-csharp
kind: recipe
recipe: rtsp-describe-and-set-up-a-stream-in-csharp
depends: [write-rtsp-describe-and-set-up-a-stream]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `rtsp` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `rtsp-describe-and-set-up-a-stream`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `rtsp-describe-and-set-up-a-stream` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Describing and Setting Up an RTSP Stream in C#
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/rtsp-describe-and-set-up-a-stream-in-csharp/`
Task, from the reader's side: Your C# test drives an RTSP session with Curl.Api against a Surl.Api server and checks the session id that SETUP returns is reused by PLAY.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold rtsp-describe-and-set-up-a-stream-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `rtsp` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py rtsp-describe-and-set-up-a-stream-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py rtsp-describe-and-set-up-a-stream-in-csharp` and `build.py --only rtsp-describe-and-set-up-a-stream-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
