# Write the recipe socks4a-let-the-proxy-resolve-the-name
key: write-socks4a-let-the-proxy-resolve-the-name
kind: recipe
recipe: socks4a-let-the-proxy-resolve-the-name
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `socks4a` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `socks4a-let-the-proxy-resolve-the-name`). The surface is the console (surl and curl).

Title: Letting a SOCKS4a Proxy Resolve the Host Name
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/socks4a-let-the-proxy-resolve-the-name/`
Task, from the reader's side: Your client must not look up host names itself; you want surl as a SOCKS4a proxy that resolves them, and to see that curl sends the name, not an address.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold socks4a-let-the-proxy-resolve-the-name` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `socks4a` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py socks4a-let-the-proxy-resolve-the-name` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py socks4a-let-the-proxy-resolve-the-name` and `build.py --only socks4a-let-the-proxy-resolve-the-name` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
