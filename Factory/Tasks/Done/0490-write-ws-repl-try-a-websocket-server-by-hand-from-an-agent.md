# Write the recipe ws-repl-try-a-websocket-server-by-hand-from-an-agent
key: write-ws-repl-try-a-websocket-server-by-hand-from-an-agent
kind: recipe
recipe: ws-repl-try-a-websocket-server-by-hand-from-an-agent
depends: [write-ws-repl-try-a-websocket-server-by-hand]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ws-repl` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ws-repl-try-a-websocket-server-by-hand`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ws-repl-try-a-websocket-server-by-hand` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Trying a WebSocket Server by Hand from an Agent
Place: `Book/parts/06-scenarios/chapters/09-diagnosing-a-failing-client/recipes/ws-repl-try-a-websocket-server-by-hand-from-an-agent/`
Task, from the reader's side: Your agent explores an unfamiliar WebSocket server through curl-mcp, sending messages one at a time and reading each reply.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ws-repl-try-a-websocket-server-by-hand-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ws-repl` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ws-repl-try-a-websocket-server-by-hand-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ws-repl-try-a-websocket-server-by-hand-from-an-agent` and `build.py --only ws-repl-try-a-websocket-server-by-hand-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 07:19 lane-1: started as author
- 2026-12-11 07:58 lane-1 (author): written. Scaffolded; `try-websocket.cs` (MCP SDK 2.4.0) starts a surl-mcp `--ws-echo` server and sends each message as one curl-mcp `curl` call with `-sS -m 10 --ws-repl` and the line as `stdin`, then decodes surl-mcp `get_exchanges` frames (unmasking client frames). 9 cases: three single-message calls (solution, one exchange per call, ping/pong 13 bytes), slashes, no stdin, `--max-message 10` close 1009, no `--ws-echo` (exitCode 8), with `--ws-subprotocol` (exitCode 2), `--no-ws-repl` (exitCode 28). Expected outputs taken from the same program with the pinned console curl in place of the tool call (all 9 printed as written). `lint.py` 0 findings; `build.py --only` clean; plan row `drafted` (scaffold set it). **verify.py (Windows, .rel/p33): broken, 3 of 9 pass** (refused-upgrade, no-subprotocol, no-ws-repl); solution, one-exchange-per-call and ping-answered time out at 60 s; slashes, no-stdin and too-big get exitCode 28, nothing sent. Found: curl-mcp's `curl` tool does not pass `stdin` to `--ws-repl` (`WebSocketReplExtension.cs:20` reads `Console.OpenStandardInput()`, the MCP stream in curl-mcp); `-d @-` does get it; a third `--ws-repl` call in one host never answers. Default taken (Policy/Defaults, failing case: program or book): the program, since the tool's own description and the console twin agree with the recipe; the recipe is not bent, and the Curl fault is in the inbox for the planner. Default taken: no edit to the console twin's See Also (Policy/Lanes.md over the task); revision task proposed in the inbox. Also inboxed: the twin's too-big claim "the lines after it are never sent" is contradicted by surl-mcp's record in one run. No Surl request row: surl serves this fully. Probe servers I started (ports 18431, 18441) stopped by PID; port 18432 was another process's and left alone.
- 2026-12-11 07:41 lane-1: verify ws-repl-try-a-websocket-server-by-hand-from-an-agent: exit 1:   case too-big: stdout 'sent: short | this one is far too long | never sent\nreply: (nothing)\nexitCode 28, isError true\ncurl: (28) Connection timed out after 10014 milliseconds\nexchange 1: HTTP/1.1 101 Switching Protocols\n  client: \n  server: \n' does not match /\Asent: short \| this one is far
- 2026-12-11 07:41 lane-1: review of ws-repl-try-a-websocket-server-by-hand-from-an-agent: a separate reviewer run started
- 2026-12-11 07:42 lane-1: review of ws-repl-try-a-websocket-server-by-hand-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 07:42 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 07:46 lane-1: verify ws-repl-try-a-websocket-server-by-hand-from-an-agent: exit 1:   case too-big: stdout 'sent: short | this one is far too long | never sent\nreply: (nothing)\nexitCode 28, isError true\ncurl: (28) Connection timed out after 10003 milliseconds\nexchange 1: HTTP/1.1 101 Switching Protocols\n  client: \n  server: \n' does not match /\Asent: short \| this one is far
- 2026-12-11 07:46 lane-1: gates passed; done
