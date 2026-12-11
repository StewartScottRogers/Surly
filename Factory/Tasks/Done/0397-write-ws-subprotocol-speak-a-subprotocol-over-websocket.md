# Write the recipe ws-subprotocol-speak-a-subprotocol-over-websocket
key: write-ws-subprotocol-speak-a-subprotocol-over-websocket
kind: recipe
recipe: ws-subprotocol-speak-a-subprotocol-over-websocket
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ws-subprotocol` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ws-subprotocol-speak-a-subprotocol-over-websocket`). The surface is the console (surl and curl).

Title: Speaking STOMP, WAMP or GraphQL Subscriptions over WebSocket
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/ws-subprotocol-speak-a-subprotocol-over-websocket/`
Task, from the reader's side: Your server speaks STOMP 1.2, WAMP or graphql-transport-ws over WebSocket, and you want curl to name the subprotocol and send its opening messages with --ws-subprotocol.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ws-subprotocol-speak-a-subprotocol-over-websocket` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ws-subprotocol` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ws-subprotocol-speak-a-subprotocol-over-websocket` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ws-subprotocol-speak-a-subprotocol-over-websocket` and `build.py --only ws-subprotocol-speak-a-subprotocol-over-websocket` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 23:04 lane-2: started as author
- 2026-12-10 23:40 lane-2 (author): scaffolded and wrote `recipe.yml` (10 cases) and `recipe.adoc`. `verify.py ws-subprotocol-speak-a-subprotocol-over-websocket` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): verified, 10 of 10 pass. `lint.py` 0 findings; `build.py --only` rendered. Plan row `drafted` (by scaffold). Found: Surl has no WebSocket subprotocol server and does not answer `Sec-WebSocket-Protocol`; `surl --ws-echo` echoes the opening messages, which is what the recipe shows and says, claiming only what curl sends (Curl ADR-1085 for the rest, cited). The pinned curl writes the close frame's status bytes (03 E9) to stdout when surl closes on `--idle-timeout`, so the recipe uses `-m 2` (exit 28) instead and makes no claim about that. Defaults taken: tier advanced and chapter 03-protocols-for-programs (as planned); title kept; schema 1; solution is graphql-transport-ws because STOMP frames end in NUL bytes that would reach the HTML, so STOMP cases use `stdout-matches` with `\x00`. Bibliography gained `curl-adr-1085`. Question for the author (a Surl subprotocol server) in the inbox. Review lane still to run.
- 2026-12-10 23:12 lane-2: verify ws-subprotocol-speak-a-subprotocol-over-websocket: exit 0: ws-subprotocol-speak-a-subprotocol-over-websocket: verified
- 2026-12-10 23:12 lane-2: review of ws-subprotocol-speak-a-subprotocol-over-websocket: a separate reviewer run started
- 2026-12-10 23:16 lane-2: review of ws-subprotocol-speak-a-subprotocol-over-websocket: the reviewer run ended after 4 min, exit 0
- 2026-12-10 23:16 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 23:17 lane-2: verify ws-subprotocol-speak-a-subprotocol-over-websocket: exit 0: ws-subprotocol-speak-a-subprotocol-over-websocket: verified
- 2026-12-10 23:17 lane-2: gates passed; done
