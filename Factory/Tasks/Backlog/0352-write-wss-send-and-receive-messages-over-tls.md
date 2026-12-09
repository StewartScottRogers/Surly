# Write the recipe wss-send-and-receive-messages-over-tls
key: write-wss-send-and-receive-messages-over-tls
kind: recipe
recipe: wss-send-and-receive-messages-over-tls
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `wss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `wss-send-and-receive-messages-over-tls`). The surface is the console (surl and curl).

Title: Sending and Receiving WebSocket Messages over TLS
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/wss-send-and-receive-messages-over-tls/`
Task, from the reader's side: Your web app talks to its server over wss://; you want a surl WebSocket server on TLS with your own certificate, and curl to send a message and read the reply.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold wss-send-and-receive-messages-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `wss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py wss-send-and-receive-messages-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py wss-send-and-receive-messages-over-tls` and `build.py --only wss-send-and-receive-messages-over-tls` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
