# Write the recipe client-hints-send-user-agent-client-hints-from-an-agent
key: write-client-hints-send-user-agent-client-hints-from-an-agent
kind: recipe
recipe: client-hints-send-user-agent-client-hints-from-an-agent
depends: [write-client-hints-send-user-agent-client-hints]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `client-hints` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `client-hints-send-user-agent-client-hints`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `client-hints-send-user-agent-client-hints` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Sending User-Agent Client Hints from an Agent
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/client-hints-send-user-agent-client-hints-from-an-agent/`
Task, from the reader's side: Your agent fetches a page through curl-mcp with client hints, to see the version a browser would get.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold client-hints-send-user-agent-client-hints-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `client-hints` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py client-hints-send-user-agent-client-hints-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py client-hints-send-user-agent-client-hints-from-an-agent` and `build.py --only client-hints-send-user-agent-client-hints-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:17 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded and wrote the recipe (recipe.yml, recipe.adoc, send-hints.cs; the template's program.cs removed). curl-mcp 0.4.0-preview.17's `transfer` has no client-hints field, so the agent uses the `curl` tool with `--client-hints`, `--no-client-hints`, `--resolve`, `--http1.1`, `--cacert`, `-A`, `-H`; surl-mcp's `get_exchanges` shows the hints arriving. surl-mcp has no server that answers by the hints (no Accept-CH, same file whatever is sent), so the recipe shows what the server is given and says so; added row 22 to the Surl request (Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md). verify.py (source .rel/p33/env.sh): **verified**, 8 of 8 cases pass on windows. lint.py: one finding, the allowed forward reference to client-hints-send-user-agent-client-hints-in-csharp. build.py --only: clean. Plan row already `drafted` (set by scaffold). No Curl fault found. Defaults taken: tier advanced, chapter 01-newer-http, title as planned (all from the plan row); a decision not in Policy/Defaults: the agent's 'version a browser would get' is shown by sending a browser's hints by hand through `transfer`'s headers, since no surl server varies its answer. Inbox line written; review lane still to run.
- 2026-12-11 06:21 lane-2: verify client-hints-send-user-agent-client-hints-from-an-agent: exit 0: client-hints-send-user-agent-client-hints-from-an-agent: verified
- 2026-12-11 06:21 lane-2: review of client-hints-send-user-agent-client-hints-from-an-agent: a separate reviewer run started
- 2026-12-11 06:22 lane-2: review of client-hints-send-user-agent-client-hints-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 06:22 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:23 lane-2: verify client-hints-send-user-agent-client-hints-from-an-agent: exit 0: client-hints-send-user-agent-client-hints-from-an-agent: verified
- 2026-12-11 06:23 lane-2: gates passed; done
