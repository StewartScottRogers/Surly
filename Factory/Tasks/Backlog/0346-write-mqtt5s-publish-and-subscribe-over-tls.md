# Write the recipe mqtt5s-publish-and-subscribe-over-tls
key: write-mqtt5s-publish-and-subscribe-over-tls
kind: recipe
recipe: mqtt5s-publish-and-subscribe-over-tls
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mqtt5s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `mqtt5s-publish-and-subscribe-over-tls`). The surface is the console (surl and curl).

Title: Publishing and Subscribing with MQTT 5 over TLS
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/mqtt5s-publish-and-subscribe-over-tls/`
Task, from the reader's side: Your devices use MQTT 5 over TLS on port 8883; you want a surl broker on mqtt5s:// with your own certificate, and curl to subscribe and publish.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold mqtt5s-publish-and-subscribe-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `mqtt5s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py mqtt5s-publish-and-subscribe-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py mqtt5s-publish-and-subscribe-over-tls` and `build.py --only mqtt5s-publish-and-subscribe-over-tls` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
