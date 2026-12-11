# Write the recipe http-file-run-a-rest-client-file-from-an-agent
key: write-http-file-run-a-rest-client-file-from-an-agent
kind: recipe
recipe: http-file-run-a-rest-client-file-from-an-agent
depends: [write-http-file-run-a-rest-client-file]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `http-file` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `http-file-run-a-rest-client-file`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `http-file-run-a-rest-client-file` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Running a .http File from the Command Line from an Agent
Place: `Book/parts/06-scenarios/chapters/10-running-in-ci-and-scripts/recipes/http-file-run-a-rest-client-file-from-an-agent/`
Task, from the reader's side: Your agent runs the requests in a .http file through curl-mcp, choosing an environment from http-client.env.json.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold http-file-run-a-rest-client-file-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `http-file` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py http-file-run-a-rest-client-file-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py http-file-run-a-rest-client-file-from-an-agent` and `build.py --only http-file-run-a-rest-client-file-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 07:11 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with plan.py; wrote recipe.yml (8 cases, schema 2, surface mcp, `protocols: [http-file]`, tools start_server and curl), recipe.adoc and run-http-file.cs. verify.py against .rel/p33 (Surl v0.1.18, Curl v0.4.0-preview.17, surl-mcp 0.1.18, curl-mcp 0.4.0, ModelContextProtocol.Core 2.4.0, dotnet 11.0.101, windows): verified, 8 of 8 pass. lint.py 0 findings; build.py --only clean; plan row already `drafted`. Found: `{{$processEnv}}` reads empty in curl-mcp's in-process curl (no environment reader passed; Curl fault, in the inbox for the planner to file). Default taken: the recipe does not bend around the fault by claiming it; the agent writes the bound address and token into `$shared` of http-client.env.json instead, which the task's own wording (an environment from http-client.env.json) covers. Default taken: an author lane may not change another recipe, so the console twin's See Also back-link is a planner revision task (inbox). Default taken: tier scenarios, chapter and title as planned. No Surl request row: surl serves everything this recipe needs.
- 2026-12-11 07:18 lane-2: verify http-file-run-a-rest-client-file-from-an-agent: exit 0: http-file-run-a-rest-client-file-from-an-agent: verified
- 2026-12-11 07:18 lane-2: review of http-file-run-a-rest-client-file-from-an-agent: a separate reviewer run started
- 2026-12-11 07:19 lane-2: review of http-file-run-a-rest-client-file-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 07:19 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 07:19 lane-2: verify http-file-run-a-rest-client-file-from-an-agent: exit 0: http-file-run-a-rest-client-file-from-an-agent: verified
- 2026-12-11 07:19 lane-2: gates passed; done
