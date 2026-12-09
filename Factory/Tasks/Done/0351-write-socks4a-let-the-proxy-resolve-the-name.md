# Write the recipe socks4a-let-the-proxy-resolve-the-name
key: write-socks4a-let-the-proxy-resolve-the-name
kind: recipe
recipe: socks4a-let-the-proxy-resolve-the-name
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `socks4a` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `socks4a-let-the-proxy-resolve-the-name`). The surface is the console (surl and curl).

Title: Letting a SOCKS4a Proxy Resolve the Host Name
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/socks4a-let-the-proxy-resolve-the-name/`
Task, from the reader's side: Your client must not look up host names itself; you want surl as a SOCKS4a proxy that resolves them, and to see that curl sends the name, not an address.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold socks4a-let-the-proxy-resolve-the-name` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `socks4a` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py socks4a-let-the-proxy-resolve-the-name` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py socks4a-let-the-proxy-resolve-the-name` and `build.py --only socks4a-let-the-proxy-resolve-the-name` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:50 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded, wrote recipe.yml (7 cases) and recipe.adoc. `verify.py socks4a-let-the-proxy-resolve-the-name` against .rel/p31: verified (windows; surl 0.1.18, curl 8.23.0). `lint.py` 0 findings; `build.py --only` rendered. Plan row already `drafted`. Defaults taken: tier advanced, chapter 08-proxies-and-tunnels, `protocols: [socks4a, socks4, http]`. Programs did what the task needs: curl sends 0.0.0.1 plus the name; surl logs Connected to localhost, answers 5B/HostNotFound for a name it cannot resolve (curl exit 97, (91)). Inbox line added. No review.md: the review lane writes it.
- 2026-12-09 10:03 lane-1: verify socks4a-let-the-proxy-resolve-the-name: exit 0: socks4a-let-the-proxy-resolve-the-name: verified
- 2026-12-09 10:03 lane-1: review of socks4a-let-the-proxy-resolve-the-name: a separate reviewer run started
- 2026-12-09 10:04 lane-1: review of socks4a-let-the-proxy-resolve-the-name: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:04 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:04 lane-1: verify socks4a-let-the-proxy-resolve-the-name: exit 0: socks4a-let-the-proxy-resolve-the-name: verified
- 2026-12-09 10:04 lane-1: gates passed; done
