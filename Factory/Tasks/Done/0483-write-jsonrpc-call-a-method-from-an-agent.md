# Write the recipe jsonrpc-call-a-method-from-an-agent
key: write-jsonrpc-call-a-method-from-an-agent
kind: recipe
recipe: jsonrpc-call-a-method-from-an-agent
depends: [write-jsonrpc-call-a-method]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `jsonrpc` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `jsonrpc-call-a-method`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `jsonrpc-call-a-method` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling a JSON-RPC 2.0 Method over HTTP from an Agent
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/jsonrpc-call-a-method-from-an-agent/`
Task, from the reader's side: Your agent calls methods on a JSON-RPC 2.0 service through curl-mcp and must tell a result from a JSON-RPC error.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold jsonrpc-call-a-method-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `jsonrpc` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py jsonrpc-call-a-method-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py jsonrpc-call-a-method-from-an-agent` and `build.py --only jsonrpc-call-a-method-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:42 lane-2: started as author
- 2026-12-11 07:05 lane-2: drafted `jsonrpc-call-a-method-from-an-agent` (advanced/03-protocols-for-programs, surface mcp, schema 2) with `call-the-service.cs` on ModelContextProtocol.Core 2.4.0 and the console twin's `rpc-server.py` as a `servers:` fixture, byte-equal. `verify.py jsonrpc-call-a-method-from-an-agent` against `.rel/p33` (curl-mcp 0.4.0-preview.17, surl-mcp 0.1.18, Windows): **verified, 7 of 7 cases pass** (solution, what-is-sent, batch, invalid-params, only-notifications, bad-params, surl-has-no-jsonrpc). `lint.py`: one finding, the allowed forward reference `<<jsonrpc-call-a-method-in-csharp>>` (planned). `build.py --only`: clean. Plan row status `drafted` (set by the scaffold). Found: curl-mcp's `transfer` tool has no field for `--jsonrpc`, so the agent uses the `curl` tool; a JSON-RPC error is exit code 0 and no tool error, so the agent reads each reply line's `error` member. surl-mcp has no JSON-RPC server and `start_server` cannot answer a POST with a body: this recipe added to Surl request row 2 (`Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`). No Curl fault found, nothing bent to fit. Defaults taken: tier, chapter and title as planned; the console twin already links here, so no revision of it is needed. Inbox line written.
- 2026-12-11 06:45 lane-2: verify jsonrpc-call-a-method-from-an-agent: exit 0: jsonrpc-call-a-method-from-an-agent: verified
- 2026-12-11 06:45 lane-2: review of jsonrpc-call-a-method-from-an-agent: a separate reviewer run started
- 2026-12-11 06:46 lane-2: review of jsonrpc-call-a-method-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 06:46 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:46 lane-2: verify jsonrpc-call-a-method-from-an-agent: exit 0: jsonrpc-call-a-method-from-an-agent: verified
- 2026-12-11 06:46 lane-2: gates passed; done
