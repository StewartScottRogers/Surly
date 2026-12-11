# Write the recipe compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent
key: write-compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent
kind: recipe
recipe: compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent
depends: [write-compression-dictionary-receive-a-dictionary-compressed-response]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `compression-dictionary` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `compression-dictionary-receive-a-dictionary-compressed-response`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `compression-dictionary-receive-a-dictionary-compressed-response` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Receiving Responses Compressed with a Shared Dictionary from an Agent
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent/`
Task, from the reader's side: Your agent fetches repeated resources through curl-mcp with a shared dictionary, to compare the bytes sent against a plain fetch.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `compression-dictionary` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` and `build.py --only compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:23 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with `plan.py scaffold` (plan row `drafted`). Wrote `recipe.yml` (schema 2, surface mcp, `protocols: [compression-dictionary]`, 7 cases), `fetch-with-dictionary.cs` (MCP SDK 2.4.0; replaces the template's `program.cs`) and `recipe.adoc`. Probed first: curl-mcp 0.4.0-preview.17's `curl` tool runs `--compression-dictionary` as the console does (55 vs 252 bytes, exit 61 on a wrong hash); `transfer` has no field for it. surl-mcp has no dictionary server, so the site is the console twin's `dict-server.py`, the same fixtures, under `servers:`; surl-mcp `start_server` serves the same files in one case to show no `Use-As-Dictionary` (read with `get_exchanges`). Added this recipe to Surl request row 4 (`Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`). `verify.py compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` with `.rel/p33/env.sh`: **verified**, 7 of 7 pass (windows; dotnet 11.0.101, curl-mcp 0.4.0.0, surl-mcp 0.1.18). `lint.py <key>`: one finding, the allowed forward reference to `…-in-csharp` (not written yet). `build.py --only <key>`: clean. No Curl fault found. Defaults taken: tier, chapter and title as planned; the program's exit is 1 when the last tool answer is `isError` (as in the client-hints agent recipe); the console twin already links here, so no revision needed. Inbox line added. Review lane still to run.
- 2026-12-11 06:28 lane-1: verify compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent: exit 0: compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent: verified
- 2026-12-11 06:28 lane-1: review of compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent: a separate reviewer run started
- 2026-12-11 06:29 lane-1: review of compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 06:29 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:29 lane-1: verify compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent: exit 0: compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent: verified
- 2026-12-11 06:29 lane-1: gates passed; done
