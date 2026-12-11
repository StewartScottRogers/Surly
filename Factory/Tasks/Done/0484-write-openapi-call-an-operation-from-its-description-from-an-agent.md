# Write the recipe openapi-call-an-operation-from-its-description-from-an-agent
key: write-openapi-call-an-operation-from-its-description-from-an-agent
kind: recipe
recipe: openapi-call-an-operation-from-its-description-from-an-agent
depends: [write-openapi-call-an-operation-from-its-description]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `openapi` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `openapi-call-an-operation-from-its-description`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `openapi-call-an-operation-from-its-description` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling an API Operation from Its OpenAPI Description from an Agent
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/openapi-call-an-operation-from-its-description-from-an-agent/`
Task, from the reader's side: Your agent is given an OpenAPI description and must call the right operation through curl-mcp, with its parameters by name.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold openapi-call-an-operation-from-its-description-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `openapi` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py openapi-call-an-operation-from-its-description-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py openapi-call-an-operation-from-its-description-from-an-agent` and `build.py --only openapi-call-an-operation-from-its-description-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:46 lane-1: started as author
- 2026-12-11 07:20 lane-1 (author): scaffolded and wrote the recipe: `recipe.yml` (schema 2, 8 cases), `recipe.adoc`, `call-the-operation.cs` (C# on ModelContextProtocol.Core 2.4.0, human-readable-csharp skill read). A probe first showed curl-mcp's `curl` tool runs `--openapi` exactly as the console does and checks its path against `CURL_MCP_ROOT`; `transfer` has no field for it. `verify.py openapi-call-an-operation-from-its-description-from-an-agent` against `.rel/p33` (source env.sh): **verified**, 8 of 8 cases, Windows only. `lint.py` exit 0, one allowed forward reference (`openapi-call-an-operation-from-its-description-in-csharp`, planned); `build.py --only` clean. Plan row already `drafted`. The programs did what the task needs, so nothing was bent; the server is surl-mcp's `start_server --directory site` for the GET plus the console twin's `echo-server.py` stand-in, said in the recipe. Defaults taken: tier, chapter and title as planned; `protocols: [openapi]`; the agent is given the operation id and its parameters by name (no YAML parsing in the agent; the description itself picks where each parameter goes); no Surl request row (an OpenAPI API is a client feature, not a server surl lacks; the twin's arrangement fits); the unreadable-description exit code (2, ADR-1083 says 26) left out as in the twin, its question already in the inbox. No Curl fault found. Inbox line added. Review lane still to run.
- 2026-12-11 06:50 lane-1: verify openapi-call-an-operation-from-its-description-from-an-agent: exit 0: openapi-call-an-operation-from-its-description-from-an-agent: verified
- 2026-12-11 06:50 lane-1: review of openapi-call-an-operation-from-its-description-from-an-agent: a separate reviewer run started
- 2026-12-11 06:51 lane-1: review of openapi-call-an-operation-from-its-description-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 06:51 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:51 lane-1: verify openapi-call-an-operation-from-its-description-from-an-agent: exit 0: openapi-call-an-operation-from-its-description-from-an-agent: verified
- 2026-12-11 06:51 lane-1: gates passed; done
