# Write the recipe ipfs-fetch-content-through-a-gateway
key: write-ipfs-fetch-content-through-a-gateway
kind: recipe
recipe: ipfs-fetch-content-through-a-gateway
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ipfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `ipfs-fetch-content-through-a-gateway`). The surface is the console (surl and curl).

Title: Fetching ipfs:// Content through a Gateway
Place: `Book/parts/04-advanced/chapters/04-interoperability/recipes/ipfs-fetch-content-through-a-gateway/`
Task, from the reader's side: Your tool fetches ipfs:// addresses through curl, and in a test you want a local HTTP gateway made with surl to answer them, so no test reaches the public IPFS network.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ipfs-fetch-content-through-a-gateway` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ipfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py ipfs-fetch-content-through-a-gateway` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ipfs-fetch-content-through-a-gateway` and `build.py --only ipfs-fetch-content-through-a-gateway` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:44 lane-1: started as author
- 2026-12-09 lane-1 (author): scaffolded, wrote recipe.yml (7 cases) and recipe.adoc. `verify.py ipfs-fetch-content-through-a-gateway` against the pinned programs (.rel/p31): verified, 1 of 1. `lint.py` clean except two forward references (the C# and agent siblings, allowed); `build.py --only` rendered. Plan row status set to `drafted`. Findings: curl `ipfs://` works as documented with `--ipfs-gateway`; a 404 exits 0 without -f; no gateway gives exit 37. Defaults taken: tier advanced and chapter 04-interoperability as planned; `IPFS_GATEWAY` env var not claimed (no per-case environment in the schema). Inbox line written. No review.md (the runner's review lane writes it).
- 2026-12-09 09:46 lane-1: verify ipfs-fetch-content-through-a-gateway: exit 0: ipfs-fetch-content-through-a-gateway: verified
- 2026-12-09 09:46 lane-1: review of ipfs-fetch-content-through-a-gateway: a separate reviewer run started
- 2026-12-09 09:47 lane-1: review of ipfs-fetch-content-through-a-gateway: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:47 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 09:47 lane-1: verify ipfs-fetch-content-through-a-gateway: exit 0: ipfs-fetch-content-through-a-gateway: verified
- 2026-12-09 09:47 lane-1: gates passed; done
