# Write the recipe ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent
key: write-ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent
kind: recipe
recipe: ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent
depends: [write-ws-subprotocol-speak-a-subprotocol-over-websocket]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ws-subprotocol` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ws-subprotocol-speak-a-subprotocol-over-websocket`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ws-subprotocol-speak-a-subprotocol-over-websocket` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Speaking STOMP, WAMP or GraphQL Subscriptions over WebSocket from an Agent
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent/`
Task, from the reader's side: Your agent subscribes over a WebSocket subprotocol (STOMP, WAMP or graphql-transport-ws) through curl-mcp and reads the messages.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ws-subprotocol` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent` and `build.py --only ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:51 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded and wrote the recipe in advanced/03-protocols-for-programs, `surface: mcp`, `protocols: [ws-subprotocol]`, `curl-options: [--ws-subprotocol, -m, -sS, -d]`, one C# program `program.cs` on ModelContextProtocol.Core 2.4.0 with a mode argument. surl-mcp `start_server` with `--ws-echo` stands in for a subprotocol server (surl has none; the recipe says so); curl-mcp's `curl` tool runs `--ws-subprotocol`; `get_exchanges` reads the request's `Sec-WebSocket-Protocol`, the 101 (names none) and the echoed frames (one text frame per opening message). `verify.py ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent` against `.rel/p33` (Surl 0.1.18, Curl 0.4.0-preview.17, windows): verified, 10 of 10 cases pass. `lint.py <key>`: 0 findings. `build.py --only <key>`: clean. Plan row status already `drafted`. Surl request row 21 (subprotocol server) extended with this recipe. No Curl fault found. Defaults taken: tier, chapter and title as planned; an author lane must not change another recipe (Policy/Lanes.md over the task's "both ways"), so the console twin's See Also does not link here yet, a revision task for the planner (in the inbox line). Inbox line written for the author's accept. Review lane still to run.
- 2026-12-11 06:56 lane-2: verify ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent: exit 0: ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent: verified
- 2026-12-11 06:56 lane-2: review of ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent: a separate reviewer run started
- 2026-12-11 06:57 lane-2: review of ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 06:57 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:57 lane-2: verify ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent: exit 0: ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent: verified
- 2026-12-11 06:57 lane-2: gates passed; done
