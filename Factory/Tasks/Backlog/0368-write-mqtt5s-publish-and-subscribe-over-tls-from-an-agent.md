# Write the recipe mqtt5s-publish-and-subscribe-over-tls-from-an-agent
key: write-mqtt5s-publish-and-subscribe-over-tls-from-an-agent
kind: recipe
recipe: mqtt5s-publish-and-subscribe-over-tls-from-an-agent
depends: [write-mqtt5s-publish-and-subscribe-over-tls]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mqtt5s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `mqtt5s-publish-and-subscribe-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `mqtt5s-publish-and-subscribe-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Publishing and Subscribing with MQTT 5 over TLS from an Agent
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/mqtt5s-publish-and-subscribe-over-tls-from-an-agent/`
Task, from the reader's side: Your agent subscribes and publishes over mqtt5s:// through curl-mcp on a broker surl-mcp started, trusting only your certificate.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold mqtt5s-publish-and-subscribe-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `mqtt5s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py mqtt5s-publish-and-subscribe-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py mqtt5s-publish-and-subscribe-over-tls-from-an-agent` and `build.py --only mqtt5s-publish-and-subscribe-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
