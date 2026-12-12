# Write the recipe ws-extended-connect-open-a-websocket-over-http2-from-an-agent
key: write-ws-extended-connect-open-a-websocket-over-http2-from-an-agent
kind: recipe
recipe: ws-extended-connect-open-a-websocket-over-http2-from-an-agent
depends: [write-ws-extended-connect-open-a-websocket-over-http2]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ws-extended-connect` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ws-extended-connect-open-a-websocket-over-http2`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ws-extended-connect-open-a-websocket-over-http2` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Opening a WebSocket over HTTP/2 or HTTP/3 from an Agent
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/ws-extended-connect-open-a-websocket-over-http2-from-an-agent/`
Task, from the reader's side: Your agent opens a WebSocket over HTTP/2 extended CONNECT through curl-mcp and checks the server answers.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ws-extended-connect-open-a-websocket-over-http2-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ws-extended-connect` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ws-extended-connect-open-a-websocket-over-http2-from-an-agent` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ws-extended-connect-open-a-websocket-over-http2-from-an-agent` and `build.py --only ws-extended-connect-open-a-websocket-over-http2-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 17:02 lane-1: started as author
- 2026-12-11 lane-1 author: recipe written (open.cs, recipe.yml 11 cases, recipe.adoc); fixture ws-h2-front.py copied from the console twin. `verify.py` against .rel/p34 (windows): verified, 11 of 11. `lint.py` 0 findings; `build.py --only` clean; plan row already `drafted`. Defaults taken: none beyond the task text. The program starts and stops (by its own PID) the front, since surl-mcp picks its port; the TLS case of the twin is left out. Surl request: row for item 7 added to 2026-12-11T1520-Surl-bug-report.md. Inbox line written. No Curl fault.
- 2026-12-11 17:07 lane-1: verify ws-extended-connect-open-a-websocket-over-http2-from-an-agent: exit 0: ws-extended-connect-open-a-websocket-over-http2-from-an-agent: verified
- 2026-12-11 17:07 lane-1: review of ws-extended-connect-open-a-websocket-over-http2-from-an-agent: a separate reviewer run started
- 2026-12-11 17:08 lane-1: review of ws-extended-connect-open-a-websocket-over-http2-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 17:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:08 lane-1: verify ws-extended-connect-open-a-websocket-over-http2-from-an-agent: exit 0: ws-extended-connect-open-a-websocket-over-http2-from-an-agent: verified
- 2026-12-11 17:08 lane-1: gates passed; done
