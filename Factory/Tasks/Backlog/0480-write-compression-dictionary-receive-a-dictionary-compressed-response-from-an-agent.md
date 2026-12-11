# Write the recipe compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent
key: write-compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent
kind: recipe
recipe: compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent
depends: [write-compression-dictionary-receive-a-dictionary-compressed-response]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `compression-dictionary` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `compression-dictionary-receive-a-dictionary-compressed-response`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `compression-dictionary-receive-a-dictionary-compressed-response` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Receiving Responses Compressed with a Shared Dictionary from an Agent
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent/`
Task, from the reader's side: Your agent fetches repeated resources through curl-mcp with a shared dictionary, to compare the bytes sent against a plain fetch.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `compression-dictionary` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` and `build.py --only compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
