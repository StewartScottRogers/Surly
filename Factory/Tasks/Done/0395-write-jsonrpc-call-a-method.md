# Write the recipe jsonrpc-call-a-method
key: write-jsonrpc-call-a-method
kind: recipe
recipe: jsonrpc-call-a-method
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `jsonrpc` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `jsonrpc-call-a-method`). The surface is the console (surl and curl).

Title: Calling a JSON-RPC 2.0 Method over HTTP
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/jsonrpc-call-a-method/`
Task, from the reader's side: Your service speaks JSON-RPC 2.0 over HTTP, and you want to call one method, and then a batch, from the shell with --jsonrpc, with each reply paired to its call.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold jsonrpc-call-a-method` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `jsonrpc` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py jsonrpc-call-a-method` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py jsonrpc-call-a-method` and `build.py --only jsonrpc-call-a-method` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 22:44 lane-2: started as author
- 2026-12-10 23:05 lane-2 (author): scaffolded with `plan.py scaffold`; recipe.yml (19 cases), recipe.adoc, fixtures `rpc-server.py` and `batch.json`. Found: surl 0.1.18 has no JSON-RPC server (no jsonrpc subject in `surl --help`, no option to answer a POST with a body), and refuses the POST with 401; so the service is `rpc-server.py`, a Python standard-library stand-in, as in graphql-query-an-api, and the recipe says so and claims only curl's side. Curl's `--jsonrpc` matched Curl ADR-1028 (tag v0.4.0-preview.17) in every probe; nothing bent. `verify.py jsonrpc-call-a-method` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 19 of 19. Note: verify runs cases through cmd.exe on Windows, so single quotes fail; every `run` uses double quotes with `\"` (as grpc-call-a-method does), and the solution needs no inner quotes so run.ps1 is plain. `lint.py jsonrpc-call-a-method`: clean but for two forward references to the planned C# and agent twins (allowed). `build.py --only jsonrpc-call-a-method`: rendered. Plan row is `drafted`. Bibliography gained `curl-adr-1028`. Defaults taken: tier advanced and chapter 03-protocols-for-programs (as planned); title kept; `protocols: [jsonrpc]`; schema 1; Problem drops "with --jsonrpc" (an option name is not the reader's words). Inbox line written, with the question whether Surl should get a JSON-RPC responder. Review lane still to run.
- 2026-12-10 22:49 lane-2: verify jsonrpc-call-a-method: exit 0: jsonrpc-call-a-method: verified
- 2026-12-10 22:49 lane-2: review of jsonrpc-call-a-method: a separate reviewer run started
- 2026-12-10 22:52 lane-2: review of jsonrpc-call-a-method: the reviewer run ended after 3 min, exit 0
- 2026-12-10 22:52 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 22:52 lane-2: verify jsonrpc-call-a-method: exit 0: jsonrpc-call-a-method: verified
- 2026-12-10 22:52 lane-2: gates passed; done
