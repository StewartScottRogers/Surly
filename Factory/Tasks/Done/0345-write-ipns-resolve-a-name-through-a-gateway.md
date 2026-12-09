# Write the recipe ipns-resolve-a-name-through-a-gateway
key: write-ipns-resolve-a-name-through-a-gateway
kind: recipe
recipe: ipns-resolve-a-name-through-a-gateway
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ipns` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `ipns-resolve-a-name-through-a-gateway`). The surface is the console (surl and curl).

Title: Fetching an ipns:// Name through a Gateway
Place: `Book/parts/04-advanced/chapters/04-interoperability/recipes/ipns-resolve-a-name-through-a-gateway/`
Task, from the reader's side: Your tool follows ipns:// names, which can point at new content over time; you want a local gateway made with surl to answer one name, then a changed one, in a test.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ipns-resolve-a-name-through-a-gateway` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ipns` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py ipns-resolve-a-name-through-a-gateway` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ipns-resolve-a-name-through-a-gateway` and `build.py --only ipns-resolve-a-name-through-a-gateway` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:45 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded, wrote recipe.yml and recipe.adoc (tier advanced, chapter 04-interoperability, as planned; default taken: two surl gateways stand for a name that changes). `ipns://` verified as rewriting to `/ipns/<name>/<path>` on the `--ipfs-gateway`. `lint.py` 0 findings; `verify.py` result: verified, 5 cases pass on windows against Surl 0.1.18 / Curl 0.4.0-preview.15 (curl 8.23.0); `build.py --only` clean; plan row drafted; inbox line added. Programs did what the task needed; no program question. Review lane still to run.
- 2026-12-09 09:48 lane-1: verify ipns-resolve-a-name-through-a-gateway: exit 0: ipns-resolve-a-name-through-a-gateway: verified
- 2026-12-09 09:48 lane-1: review of ipns-resolve-a-name-through-a-gateway: a separate reviewer run started
- 2026-12-09 09:49 lane-1: review of ipns-resolve-a-name-through-a-gateway: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:49 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-09 09:49 lane-1: verify ipns-resolve-a-name-through-a-gateway: exit 0: ipns-resolve-a-name-through-a-gateway: verified
- 2026-12-09 09:49 lane-1: gates passed; done
