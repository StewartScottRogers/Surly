# Write the recipe connect-rpc-call-a-connect-service-from-an-agent
key: write-connect-rpc-call-a-connect-service-from-an-agent
kind: recipe
recipe: connect-rpc-call-a-connect-service-from-an-agent
depends: [write-connect-rpc-call-a-connect-service]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `connect-rpc` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `connect-rpc-call-a-connect-service`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `connect-rpc-call-a-connect-service` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling a Connect RPC Service from an Agent
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/connect-rpc-call-a-connect-service-from-an-agent/`
Task, from the reader's side: Your agent calls a Connect RPC service through curl-mcp and reads its streamed replies, one per line.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold connect-rpc-call-a-connect-service-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `connect-rpc` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py connect-rpc-call-a-connect-service-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py connect-rpc-call-a-connect-service-from-an-agent` and `build.py --only connect-rpc-call-a-connect-service-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:57 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with plan.py; wrote recipe.yml (6 cases), call-the-service.cs and recipe.adoc. The service is the console twin's stand-in connect-server.py, copied unchanged with names.json, as a `servers:` entry; surl-mcp has no Connect server and start_server cannot answer a POST with a body, so surl appears in one case refusing the POST (401, get_exchanges sees it). curl-mcp's transfer tool has no --connect-rpc field (checked with tools/list), so the program uses the curl tool. verify.py against .rel/p33 (Windows): verified, 6 of 6 cases. lint.py: one finding, the allowed forward reference to connect-rpc-call-a-connect-service-in-csharp (planned). build.py --only: clean. Plan row status was already `drafted`. Surl request row 2 now names this recipe. No Curl fault found. Defaults taken: none beyond the twin's (stand-in service, tier new-protocols from the plan). Inbox line added.
- 2026-12-11 07:00 lane-1: verify connect-rpc-call-a-connect-service-from-an-agent: exit 0: connect-rpc-call-a-connect-service-from-an-agent: verified
- 2026-12-11 07:00 lane-1: review of connect-rpc-call-a-connect-service-from-an-agent: a separate reviewer run started
- 2026-12-11 07:01 lane-1: review of connect-rpc-call-a-connect-service-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 07:01 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 07:01 lane-1: verify connect-rpc-call-a-connect-service-from-an-agent: exit 0: connect-rpc-call-a-connect-service-from-an-agent: verified
- 2026-12-11 07:01 lane-1: gates passed; done
