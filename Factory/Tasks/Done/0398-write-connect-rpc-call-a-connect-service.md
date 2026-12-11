# Write the recipe connect-rpc-call-a-connect-service
key: write-connect-rpc-call-a-connect-service
kind: recipe
recipe: connect-rpc-call-a-connect-service
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `connect-rpc` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `connect-rpc-call-a-connect-service`). The surface is the console (surl and curl).

Title: Calling a Connect RPC Service
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/connect-rpc-call-a-connect-service/`
Task, from the reader's side: Your backend is built with Connect, and you want to call a unary method and a server-streaming method from the shell with JSON messages, with --connect-rpc and no generated client code.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold connect-rpc-call-a-connect-service` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `connect-rpc` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py connect-rpc-call-a-connect-service` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py connect-rpc-call-a-connect-service` and `build.py --only connect-rpc-call-a-connect-service` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 23:17 lane-1: started as author
- 2026-12-10 23:58 lane-1 (author): scaffolded and wrote the recipe. surl 0.1.18 has no Connect server (`surl -V` lists none; a POST gets 401), so the service is `connect-server.py`, a Python standard-library stand-in made as a fixture, with a unary `Greet`, a server-streaming `GreetMany`, `/echo/Unary`, `/echo/Stream` and `/broken/Stream`; the recipe says so and claims only curl's side, from Curl ADR-1139. 14 cases. `verify.py connect-rpc-call-a-connect-service` (source `.rel/p33/env.sh`, windows): verified, all 14 pass. `lint.py connect-rpc-call-a-connect-service`: exit 0, two forward references only (the C# and agent twins, not written yet). `build.py --only connect-rpc-call-a-connect-service`: rendered. Plan row status `drafted`. The programs do what the task needs, so nothing was bent and no question went to the inbox; no Curl fault found. The missing Connect server is Surl request item 2 (a canned answer to a POST), already there: this recipe added to its row in `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`. Bibliography gained `curl-adr-1139`. Defaults taken: tier new-protocols and chapter 03-remote-calls-and-streams (as planned); title kept; Problem drops "with --connect-rpc" (an option name is not the reader's words). Inbox line written for the author's accept. Review lane still to run.
- 2026-12-10 23:26 lane-1: verify connect-rpc-call-a-connect-service: exit 0: connect-rpc-call-a-connect-service: verified
- 2026-12-10 23:26 lane-1: review of connect-rpc-call-a-connect-service: a separate reviewer run started
- 2026-12-10 23:33 lane-1: review of connect-rpc-call-a-connect-service: the reviewer run ended after 7 min, exit 0
- 2026-12-10 23:33 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 23:33 lane-1: verify connect-rpc-call-a-connect-service: exit 0: connect-rpc-call-a-connect-service: verified
- 2026-12-10 23:33 lane-1: gates passed; done
