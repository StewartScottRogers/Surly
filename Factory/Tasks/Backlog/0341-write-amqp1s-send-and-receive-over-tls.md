# Write the recipe amqp1s-send-and-receive-over-tls
key: write-amqp1s-send-and-receive-over-tls
kind: recipe
recipe: amqp1s-send-and-receive-over-tls
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `amqp1s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `amqp1s-send-and-receive-over-tls`). The surface is the console (surl and curl).

Title: Sending and Receiving AMQP 1.0 Messages over TLS
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/amqp1s-send-and-receive-over-tls/`
Task, from the reader's side: Your service sends AMQP 1.0 messages over TLS, as to Azure Service Bus; you want a surl broker on amqp1s:// and curl to send a message and receive it.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold amqp1s-send-and-receive-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `amqp1s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py amqp1s-send-and-receive-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py amqp1s-send-and-receive-over-tls` and `build.py --only amqp1s-send-and-receive-over-tls` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
