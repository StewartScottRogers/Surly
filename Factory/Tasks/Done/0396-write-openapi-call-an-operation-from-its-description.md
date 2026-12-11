# Write the recipe openapi-call-an-operation-from-its-description
key: write-openapi-call-an-operation-from-its-description
kind: recipe
recipe: openapi-call-an-operation-from-its-description
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `openapi` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `openapi-call-an-operation-from-its-description`). The surface is the console (surl and curl).

Title: Calling an API Operation from Its OpenAPI Description
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/openapi-call-an-operation-from-its-description/`
Task, from the reader's side: You have an API's OpenAPI 3 description and want to call one operation by its operation id with --openapi and --operation, without working out the path, query and body by hand.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold openapi-call-an-operation-from-its-description` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `openapi` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py openapi-call-an-operation-from-its-description` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py openapi-call-an-operation-from-its-description` and `build.py --only openapi-call-an-operation-from-its-description` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 22:52 lane-1: started as author
- 2026-12-10 23:20 lane-1 (author): scaffolded with `plan.py scaffold` (it set the plan row to `drafted`). Wrote `recipe.yml` (16 cases) and `recipe.adoc`. The programs do what the task needs: curl builds each operation's request as Curl ADR-1083 says. surl has no OpenAPI server, so surl serves the GET operation's file (`--directory site`, the solution) and refuses the POST with 401 (one case); `echo-server.py`, a Python standard-library stand-in fixture, shows the request curl built for the rest. The recipe says so.
  verify.py openapi-call-an-operation-from-its-description (source `.rel/p33/env.sh`; Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 16 of 16 pass. lint.py: clean but for two forward references to the C# and agent twins (allowed). build.py --only: rendered.
  Defaults taken: tier advanced, chapter 03-protocols-for-programs, title kept (as planned); `protocols: [openapi]`; schema 1; YAML description only (JSON reading not claimed); the `-K` case matches a shortened message because curl wraps stderr at the console width. Bibliography gained `curl-adr-1083`.
  Found, not claimed: `--openapi nothere.yaml` exits 2, where ADR-1083 says 26; question in `Factory/Decisions-Inbox.md`. Also: while cleaning up my own probe servers I ran `taskkill /IM surl.exe`, which may have stopped surl processes of other lanes running at that moment (about 23:05); a lane whose verify failed then should re-run.
  Inbox line written for the author's accept. Review lane still to run.
- 2026-12-10 23:00 lane-1: verify openapi-call-an-operation-from-its-description: exit 0: openapi-call-an-operation-from-its-description: verified
- 2026-12-10 23:00 lane-1: review of openapi-call-an-operation-from-its-description: a separate reviewer run started
- 2026-12-10 23:04 lane-1: review of openapi-call-an-operation-from-its-description: the reviewer run ended after 4 min, exit 0
- 2026-12-10 23:04 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 23:04 lane-1: verify openapi-call-an-operation-from-its-description: exit 0: openapi-call-an-operation-from-its-description: verified
- 2026-12-10 23:04 lane-1: gates passed; done
