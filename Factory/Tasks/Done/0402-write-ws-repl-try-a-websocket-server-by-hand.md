# Write the recipe ws-repl-try-a-websocket-server-by-hand
key: write-ws-repl-try-a-websocket-server-by-hand
kind: recipe
recipe: ws-repl-try-a-websocket-server-by-hand
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ws-repl` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ws-repl-try-a-websocket-server-by-hand`). The surface is the console (surl and curl).

Title: Trying a WebSocket Server by Hand
Place: `Book/parts/06-scenarios/chapters/09-diagnosing-a-failing-client/recipes/ws-repl-try-a-websocket-server-by-hand/`
Task, from the reader's side: You want to try a WebSocket server by hand: type messages, send a ping, and see each reply, with curl --ws-repl against a surl ws server.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ws-repl-try-a-websocket-server-by-hand` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ws-repl` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ws-repl-try-a-websocket-server-by-hand` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ws-repl-try-a-websocket-server-by-hand` and `build.py --only ws-repl-try-a-websocket-server-by-hand` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 00:26 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (schema 1, 9 cases, 3 surl servers: `--ws-echo` with `-v --log-file`, `--ws-echo --max-message 10`, plain file server) and `recipe.adoc`. Found by trying the pinned programs first (Curl ADR-1037/1081/1492 give the line syntax): surl has a WebSocket echo server, so nothing was added to the Surl request and no stand-in was needed; the ping and the 1000 and 1009 closes are not shown by `--ws-repl` (ADR-1037), so those claims read surl's log. `lint.py ws-repl-try-a-websocket-server-by-hand`: 0 findings. `verify.py ws-repl-try-a-websocket-server-by-hand` (source `.rel/p33/env.sh`, Surl 0.1.18, Curl 8.23.0 port 0.4.0-preview.17, windows): **verified**, 9/9 pass. `build.py --only ws-repl-try-a-websocket-server-by-hand`: rendered, clean. Plan row status: `drafted` (already set when checked). Defaults taken: tier scenarios, chapter 09-diagnosing-a-failing-client and title as planned; `protocols: [ws-repl]`; input piped with `cat file |`, not `< file`, because the generator copies `<` into `run.ps1`, which PowerShell rejects (five existing recipes have it; noted in the inbox as a possible factory task). No Curl fault found. Inbox line written for the author's accept. Review lane still to run.
- 2026-12-11 00:35 lane-1: verify ws-repl-try-a-websocket-server-by-hand: exit 0: ws-repl-try-a-websocket-server-by-hand: verified
- 2026-12-11 00:35 lane-1: review of ws-repl-try-a-websocket-server-by-hand: a separate reviewer run started
- 2026-12-11 00:38 lane-1: review of ws-repl-try-a-websocket-server-by-hand: the reviewer run ended after 4 min, exit 0
- 2026-12-11 00:38 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 00:39 lane-1: verify ws-repl-try-a-websocket-server-by-hand: exit 0: ws-repl-try-a-websocket-server-by-hand: verified
- 2026-12-11 00:39 lane-1: gates passed; done
