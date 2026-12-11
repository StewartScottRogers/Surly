# Write the recipe sse-read-a-server-sent-events-stream-from-an-agent
key: write-sse-read-a-server-sent-events-stream-from-an-agent
kind: recipe
recipe: sse-read-a-server-sent-events-stream-from-an-agent
depends: [write-sse-read-a-server-sent-events-stream]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `sse` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `sse-read-a-server-sent-events-stream`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `sse-read-a-server-sent-events-stream` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading a Server-Sent Events Stream from an Agent
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/sse-read-a-server-sent-events-stream-from-an-agent/`
Task, from the reader's side: Your agent watches a Server-Sent Events stream through curl-mcp and reports each event until a given one arrives.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold sse-read-a-server-sent-events-stream-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `sse` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py sse-read-a-server-sent-events-stream-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py sse-read-a-server-sent-events-stream-from-an-agent` and `build.py --only sse-read-a-server-sent-events-stream-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 07:06 lane-1: started as author
- 2026-12-11 07:40 lane-1 (author): scaffolded with `plan.py scaffold`; the template's `program.cs` replaced by `watch-the-stream.cs` (C# on ModelContextProtocol.Core 2.4.0). curl-mcp 0.4.0-preview.17 `tools/list`: `transfer` has no field for `--sse`, so the watch goes through the `curl` tool (`--sse`, `-s`, `-S`, `-v`, `-f`, `-m`). Stream: the console twin's stand-in `sse-server.py`, copied unchanged as a fixture and run as a `servers:` entry; surl-mcp has no event server (one case: `start_server` serves event text as text/plain, `get_exchanges` one exchange). Surl request row 12 already existed; this recipe added to it. `verify.py sse-read-a-server-sent-events-stream-from-an-agent` against `.rel/p33` (Windows): **verified**, 7 of 7 cases. `lint.py` 0 findings; `build.py --only` rendered clean. Plan row status `drafted` (set by scaffold). No Curl fault found. Default taken: the `curl` tool answers only once curl has ended, so "reports each event until a given one arrives" is read as the agent bounding the watch with `-m` and reporting the events up to the awaited id from the finished answer; the recipe says the tool cannot stop the stream at that event. Default taken: tier and chapter as planned (new-protocols, 03-remote-calls-and-streams). Inbox line written for the author's accept.
- 2026-12-11 07:10 lane-1: verify sse-read-a-server-sent-events-stream-from-an-agent: exit 0: sse-read-a-server-sent-events-stream-from-an-agent: verified
- 2026-12-11 07:10 lane-1: review of sse-read-a-server-sent-events-stream-from-an-agent: a separate reviewer run started
- 2026-12-11 07:11 lane-1: review of sse-read-a-server-sent-events-stream-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 07:11 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 07:11 lane-1: verify sse-read-a-server-sent-events-stream-from-an-agent: exit 0: sse-read-a-server-sent-events-stream-from-an-agent: verified
- 2026-12-11 07:11 lane-1: gates passed; done
