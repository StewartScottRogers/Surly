# Write the recipe structured-fields-read-typed-response-fields-from-an-agent
key: write-structured-fields-read-typed-response-fields-from-an-agent
kind: recipe
recipe: structured-fields-read-typed-response-fields-from-an-agent
depends: [write-structured-fields-read-typed-response-fields]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `structured-fields` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `structured-fields-read-typed-response-fields`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `structured-fields-read-typed-response-fields` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading Structured Response Fields from an Agent
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/structured-fields-read-typed-response-fields-from-an-agent/`
Task, from the reader's side: Your agent reads a response's Structured Fields through curl-mcp to decide whether it was served from a cache.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold structured-fields-read-typed-response-fields-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `structured-fields` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py structured-fields-read-typed-response-fields-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py structured-fields-read-typed-response-fields-from-an-agent` and `build.py --only structured-fields-read-typed-response-fields-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:29 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with plan.py (which set the plan row to `drafted`); wrote recipe.yml (8 cases, schema 2, surface mcp), read-cache-status.cs (MCP SDK, ModelContextProtocol.Core 2.4.0) and recipe.adoc. Found by probing the pinned hosts: curl-mcp's `curl` tool runs `--structured-fields` with `-w` as the console does; its `transfer` tool has no field for it and answers headers untyped; surl-mcp 0.1.18 sends no Structured Field and `start_server` has no header argument, so the site is the console twin's `sf-server.py` as a fixture, and this recipe was added to item 3 of the Surl request (Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md). verify.py (source .rel/p33/env.sh, Windows): **verified**, 8 of 8 pass. lint.py: one finding, the forward reference to the parked C# twin `structured-fields-read-typed-response-fields-in-csharp` (allowed; the console twin links it the same way). build.py --only: clean. The programs did what the task needs, so the 'not bent to fit' box does not apply and is left unticked. Default taken: the agent's decision matches curl's typed text (`hit=Boolean true`), since no curl-mcp tool returns Structured Fields as JSON values; recorded in Factory/Decisions-Inbox.md with the line for the author's accept.
- 2026-12-11 06:33 lane-2: verify structured-fields-read-typed-response-fields-from-an-agent: exit 0: structured-fields-read-typed-response-fields-from-an-agent: verified
- 2026-12-11 06:33 lane-2: review of structured-fields-read-typed-response-fields-from-an-agent: a separate reviewer run started
- 2026-12-11 06:34 lane-2: review of structured-fields-read-typed-response-fields-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 06:34 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:35 lane-2: verify structured-fields-read-typed-response-fields-from-an-agent: exit 0: structured-fields-read-typed-response-fields-from-an-agent: verified
- 2026-12-11 06:35 lane-2: gates passed; done
