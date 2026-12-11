# Write the recipe grpc-web-call-a-grpc-web-service-from-an-agent
key: write-grpc-web-call-a-grpc-web-service-from-an-agent
kind: recipe
recipe: grpc-web-call-a-grpc-web-service-from-an-agent
depends: [write-grpc-web-call-a-grpc-web-service]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `grpc-web` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `grpc-web-call-a-grpc-web-service`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `grpc-web-call-a-grpc-web-service` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling a gRPC-Web Service from an Agent
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/grpc-web-call-a-grpc-web-service-from-an-agent/`
Task, from the reader's side: Your agent calls a gRPC-Web endpoint through curl-mcp and reports the grpc-status and message when a call fails.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold grpc-web-call-a-grpc-web-service-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `grpc-web` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py grpc-web-call-a-grpc-web-service-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py grpc-web-call-a-grpc-web-service-from-an-agent` and `build.py --only grpc-web-call-a-grpc-web-service-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 07:01 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded and wrote the recipe: `recipe.yml` (5 cases), `recipe.adoc`, `call-the-service.cs` (C# on ModelContextProtocol.Core 2.4.0), `mcp.json`. curl-mcp's `transfer` tool has no `--grpc-web` field (tools/list probed), so the calls go through its `curl` tool. surl-mcp has no gRPC-Web service (its gRPC server answers grpc-status 12, `content-type not served`), so the service is the console twin's stand-in `grpc-web-server.py`, copied byte for byte; the recipe says so and claims only what curl-mcp sends and answers. Surl request row 11 already existed; this recipe added to it. `verify.py grpc-web-call-a-grpc-web-service-from-an-agent` with `.rel/p33/env.sh`: first run broken (surl case also printed `grpc-accept-encoding`; the program now prints only content-type, grpc-status, grpc-message), second run **verified**, 5 of 5 cases, Windows. `lint.py` exit 0, one allowed forward reference (`grpc-web-call-a-grpc-web-service-in-csharp`, planned); `build.py --only` clean. Plan row status `drafted`. Inbox line added. Defaults taken: none beyond the written ones (stand-in service where surl has none, per the task). No Curl fault found.
- 2026-12-11 07:05 lane-2: verify grpc-web-call-a-grpc-web-service-from-an-agent: exit 0: grpc-web-call-a-grpc-web-service-from-an-agent: verified
- 2026-12-11 07:05 lane-2: review of grpc-web-call-a-grpc-web-service-from-an-agent: a separate reviewer run started
- 2026-12-11 07:06 lane-2: review of grpc-web-call-a-grpc-web-service-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 07:06 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 07:06 lane-2: verify grpc-web-call-a-grpc-web-service-from-an-agent: exit 0: grpc-web-call-a-grpc-web-service-from-an-agent: verified
- 2026-12-11 07:06 lane-2: gates passed; done
