# Write the recipe amqp1s-send-and-receive-over-tls-from-an-agent
key: write-amqp1s-send-and-receive-over-tls-from-an-agent
kind: recipe
recipe: amqp1s-send-and-receive-over-tls-from-an-agent
depends: [write-amqp1s-send-and-receive-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `amqp1s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `amqp1s-send-and-receive-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `amqp1s-send-and-receive-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Sending and Receiving AMQP 1.0 Messages over TLS from an Agent
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/amqp1s-send-and-receive-over-tls-from-an-agent/`
Task, from the reader's side: Your agent sends and receives one AMQP 1.0 message over amqp1s:// through curl-mcp, on a broker surl-mcp started.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold amqp1s-send-and-receive-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `amqp1s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py amqp1s-send-and-receive-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py amqp1s-send-and-receive-over-tls-from-an-agent` and `build.py --only amqp1s-send-and-receive-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:03 lane-1: started as author
- 2026-12-09 lane-1 (author): scaffolded and wrote recipe.yml, program.cs, recipe.adoc. `verify.py` run against the pinned programs (.rel/p31): verified, 8 cases. `lint.py` 0 findings; `build.py --only` rendered; plan row status `drafted`. Defaults taken: tier new-protocols, chapter 06-securing-the-new-protocols (as planned); `protocols: [amqp1s, amqp1]`; no --allow-anonymous or plaintext-wrong-password cases (console twin has them); stdout-matches used where curl's exact message was not pinned. Not done: the console twin's See Also does not link to this recipe (another recipe; the author lane may not edit it) - a revision task for the twin should add it. Decisions-Inbox line written. No program fault found.
- 2026-12-09 10:05 lane-1: verify amqp1s-send-and-receive-over-tls-from-an-agent: exit 0: amqp1s-send-and-receive-over-tls-from-an-agent: verified
- 2026-12-09 10:06 lane-1: review of amqp1s-send-and-receive-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-09 10:07 lane-1: review of amqp1s-send-and-receive-over-tls-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:07 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:07 lane-1: verify amqp1s-send-and-receive-over-tls-from-an-agent: exit 0: amqp1s-send-and-receive-over-tls-from-an-agent: verified
- 2026-12-09 10:07 lane-1: gates passed; done
