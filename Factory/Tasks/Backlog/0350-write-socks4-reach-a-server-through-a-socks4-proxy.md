# Write the recipe socks4-reach-a-server-through-a-socks4-proxy
key: write-socks4-reach-a-server-through-a-socks4-proxy
kind: recipe
recipe: socks4-reach-a-server-through-a-socks4-proxy
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `socks4` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `socks4-reach-a-server-through-a-socks4-proxy`). The surface is the console (surl and curl).

Title: Going through a SOCKS4 Proxy
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/socks4-reach-a-server-through-a-socks4-proxy/`
Task, from the reader's side: An older client in your test only speaks SOCKS4; you want surl to be the SOCKS4 proxy and see that curl reaches a server only through it.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold socks4-reach-a-server-through-a-socks4-proxy` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `socks4` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py socks4-reach-a-server-through-a-socks4-proxy` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py socks4-reach-a-server-through-a-socks4-proxy` and `build.py --only socks4-reach-a-server-through-a-socks4-proxy` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
