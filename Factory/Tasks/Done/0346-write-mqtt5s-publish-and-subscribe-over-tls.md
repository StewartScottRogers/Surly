# Write the recipe mqtt5s-publish-and-subscribe-over-tls
key: write-mqtt5s-publish-and-subscribe-over-tls
kind: recipe
recipe: mqtt5s-publish-and-subscribe-over-tls
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mqtt5s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `mqtt5s-publish-and-subscribe-over-tls`). The surface is the console (surl and curl).

Title: Publishing and Subscribing with MQTT 5 over TLS
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/mqtt5s-publish-and-subscribe-over-tls/`
Task, from the reader's side: Your devices use MQTT 5 over TLS on port 8883; you want a surl broker on mqtt5s:// with your own certificate, and curl to subscribe and publish.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold mqtt5s-publish-and-subscribe-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `mqtt5s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py mqtt5s-publish-and-subscribe-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py mqtt5s-publish-and-subscribe-over-tls` and `build.py --only mqtt5s-publish-and-subscribe-over-tls` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:45 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote `mqtt5s-publish-and-subscribe-over-tls` (protocols: [mqtt5s]; 9 cases). `verify.py` against p31 (Surl 0.1.18, Curl 8.23.0): first run broken (plain-client case: exit 56, I had not claimed an exit), fixed the claim to exit 56 as observed, second run verified. lint 0 findings; build --only clean; plan row drafted (set by the tooling). Defaults taken: tier new-protocols, chapter 06-securing-the-new-protocols (as planned); no login in this recipe (mqtt5-publish-and-subscribe covers it over mqtt5s); -k shown only as proof the certificate is the sole obstacle; port from pool, 8883 mentioned in prose. Review lane still to run.
- 2026-12-09 09:48 lane-1: verify mqtt5s-publish-and-subscribe-over-tls: exit 0: mqtt5s-publish-and-subscribe-over-tls: verified
- 2026-12-09 09:48 lane-1: review of mqtt5s-publish-and-subscribe-over-tls: a separate reviewer run started
- 2026-12-09 09:49 lane-1: review of mqtt5s-publish-and-subscribe-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:49 lane-1: the reviewer changed recipe.yml; lint, verify and build again
- 2026-12-09 09:49 lane-1: verify mqtt5s-publish-and-subscribe-over-tls: exit 0: mqtt5s-publish-and-subscribe-over-tls: verified
- 2026-12-09 09:49 lane-1: gates passed; done
