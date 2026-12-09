# Write the recipe mqtt5s-publish-and-subscribe-over-tls-from-an-agent
key: write-mqtt5s-publish-and-subscribe-over-tls-from-an-agent
kind: recipe
recipe: mqtt5s-publish-and-subscribe-over-tls-from-an-agent
depends: [write-mqtt5s-publish-and-subscribe-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mqtt5s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `mqtt5s-publish-and-subscribe-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `mqtt5s-publish-and-subscribe-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Publishing and Subscribing with MQTT 5 over TLS from an Agent
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/mqtt5s-publish-and-subscribe-over-tls-from-an-agent/`
Task, from the reader's side: Your agent subscribes and publishes over mqtt5s:// through curl-mcp on a broker surl-mcp started, trusting only your certificate.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold mqtt5s-publish-and-subscribe-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `mqtt5s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py mqtt5s-publish-and-subscribe-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py mqtt5s-publish-and-subscribe-over-tls-from-an-agent` and `build.py --only mqtt5s-publish-and-subscribe-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:13 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote `mqtt5s-publish-and-subscribe-over-tls-from-an-agent` (protocols: [mqtt5s]; 6 cases: solution, later-subscriber, untrusted-certificate, wrong-name, plain-client, needs-a-certificate). `verify.py` against p31 (Surl 0.1.18, Curl 8.23.0 / curl-mcp 0.4.0-preview.15): verified on the first run. lint 0 findings; build --only clean; plan row drafted. Defaults taken: tier new-protocols, chapter 06-securing-the-new-protocols (as planned); wait on exchange_ended between publish and subscribe (no sleep); no login cases (the console twin and mqtt5-publish-and-subscribe cover them). Twin console recipe does not link back in See Also (not mine to edit). Review lane still to run.
- 2026-12-09 10:16 lane-1: verify mqtt5s-publish-and-subscribe-over-tls-from-an-agent: exit 0: mqtt5s-publish-and-subscribe-over-tls-from-an-agent: verified
- 2026-12-09 10:16 lane-1: review of mqtt5s-publish-and-subscribe-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-09 10:18 lane-1: review of mqtt5s-publish-and-subscribe-over-tls-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:18 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:18 lane-1: verify mqtt5s-publish-and-subscribe-over-tls-from-an-agent: exit 0: mqtt5s-publish-and-subscribe-over-tls-from-an-agent: verified
- 2026-12-09 10:18 lane-1: gates passed; done
