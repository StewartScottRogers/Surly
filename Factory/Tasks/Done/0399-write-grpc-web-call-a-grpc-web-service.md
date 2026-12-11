# Write the recipe grpc-web-call-a-grpc-web-service
key: write-grpc-web-call-a-grpc-web-service
kind: recipe
recipe: grpc-web-call-a-grpc-web-service
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `grpc-web` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `grpc-web-call-a-grpc-web-service`). The surface is the console (surl and curl).

Title: Calling a gRPC-Web Service
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/grpc-web-call-a-grpc-web-service/`
Task, from the reader's side: Your browser app calls its backend by gRPC-Web, and you want to call the same method from the shell with --grpc-web and see its grpc-status.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold grpc-web-call-a-grpc-web-service` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `grpc-web` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py grpc-web-call-a-grpc-web-service` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py grpc-web-call-a-grpc-web-service` and `build.py --only grpc-web-call-a-grpc-web-service` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 23:33 lane-2: started as author
- 2026-12-10 23:59 lane-2 (author): scaffolded with plan.py (plan row now `drafted`); wrote recipe.yml (schema 2, 15 cases) and recipe.adoc. surl 0.1.18 has no gRPC-Web server: its HTTP server answers the POST 401 (case `surl-http-refuses`); its gRPC server, over `--http2-prior-knowledge`, answers trailers-only `application/grpc`, grpc-status 12 `content-type not served`, which curl writes as received with exit 0 (case `surl-grpc-refuses-grpc-web`). So the service is the fixture `grpc-web-server.py` (Python standard library), and the recipe says so. The request message (protobuf `0A 03 Ada`) is made by a `setup:` line, since a text fixture cannot hold the bytes. Every behaviour matched Curl ADR-1132; no Curl fault. `verify.py grpc-web-call-a-grpc-web-service` with `.rel/p33/env.sh` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): verified, 15 of 15 pass. `lint.py` clean but for the two allowed forward references (the C# and agent twins); `build.py --only` clean. Defaults taken: tier new-protocols and chapter 03-remote-calls-and-streams (as planned); title kept; schema 2 for `setup:`; Problem drops the option name, as the Connect and JSON-RPC recipes do; `--jsonrpc`/`--graphql` conflicts not claimed (only `--connect-rpc` has a case). Bibliography: added `curl-adr-1132`, `protobuf-encoding`. Surl request row 11 added to Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md. Inbox line written. Review lane still to run.
- 2026-12-10 23:45 lane-2: verify grpc-web-call-a-grpc-web-service: exit 0: grpc-web-call-a-grpc-web-service: verified
- 2026-12-10 23:45 lane-2: review of grpc-web-call-a-grpc-web-service: a separate reviewer run started
- 2026-12-10 23:48 lane-2: review of grpc-web-call-a-grpc-web-service: the reviewer run ended after 3 min, exit 0
- 2026-12-10 23:48 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 23:49 lane-2: verify grpc-web-call-a-grpc-web-service: exit 0: grpc-web-call-a-grpc-web-service: verified
- 2026-12-10 23:49 lane-2: gates passed; done
