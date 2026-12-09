# Write the recipe wss-send-and-receive-messages-over-tls
key: write-wss-send-and-receive-messages-over-tls
kind: recipe
recipe: wss-send-and-receive-messages-over-tls
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `wss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `wss-send-and-receive-messages-over-tls`). The surface is the console (surl and curl).

Title: Sending and Receiving WebSocket Messages over TLS
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/wss-send-and-receive-messages-over-tls/`
Task, from the reader's side: Your web app talks to its server over wss://; you want a surl WebSocket server on TLS with your own certificate, and curl to send a message and read the reply.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold wss-send-and-receive-messages-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `wss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py wss-send-and-receive-messages-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py wss-send-and-receive-messages-over-tls` and `build.py --only wss-send-and-receive-messages-over-tls` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:51 lane-1: started as author
- 2026-12-09 lane-1 author: wrote `wss-send-and-receive-messages-over-tls` (4 cases). `verify.py`: verified against Surl v0.1.18 and Curl v0.4.0-preview.15 (.rel/p31). `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. Found: pinned curl sends a ws message only with `-T`; it then waits, so the recipe uses `-m 2` and claims exit 28 with the echo on stdout; `-d` sent nothing back. Defaults taken: tier secure-servers, chapter 02-serving-over-tls (as planned); exit 28 treated as the normal end. Inbox line written. Review lane still to run.
- 2026-12-09 09:55 lane-1: verify wss-send-and-receive-messages-over-tls: exit 0: wss-send-and-receive-messages-over-tls: verified
- 2026-12-09 09:55 lane-1: review of wss-send-and-receive-messages-over-tls: a separate reviewer run started
- 2026-12-09 09:55 lane-1: review of wss-send-and-receive-messages-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:55 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 09:55 lane-1: verify wss-send-and-receive-messages-over-tls: exit 0: wss-send-and-receive-messages-over-tls: verified
- 2026-12-09 09:55 lane-1: gates passed; done
