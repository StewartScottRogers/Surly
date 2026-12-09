# Write the recipe ipfs-fetch-content-through-a-gateway-in-csharp
key: write-ipfs-fetch-content-through-a-gateway-in-csharp
kind: recipe
recipe: ipfs-fetch-content-through-a-gateway-in-csharp
depends: [write-ipfs-fetch-content-through-a-gateway]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ipfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `ipfs-fetch-content-through-a-gateway`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `ipfs-fetch-content-through-a-gateway` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching ipfs:// Content through a Gateway in C#
Place: `Book/parts/04-advanced/chapters/04-interoperability/recipes/ipfs-fetch-content-through-a-gateway-in-csharp/`
Task, from the reader's side: Your C# code fetches ipfs:// content with Curl.Api; in its test you serve the content from a Surl.Api gateway and point curl at it.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ipfs-fetch-content-through-a-gateway-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ipfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py ipfs-fetch-content-through-a-gateway-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ipfs-fetch-content-through-a-gateway-in-csharp` and `build.py --only ipfs-fetch-content-through-a-gateway-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:07 lane-1: started as author
- 2026-12-09 lane-1 (author): scaffolded and wrote the recipe. verify.py: verified (2 cases, pins p31). lint 0 findings; build --only clean; plan row already drafted.
  Found: Curl.Api has no ipfs support (UnsupportedProtocol, even with IPFS_GATEWAY set); only the console curl rewrites ipfs://. Not bent: the recipe shows the refusal and the hand-built gateway address. Default taken: document the refusal as the solution; question inboxed (decision-pending); no program task filed.
  Defaults taken: tier advanced, chapter 04-interoperability (as planned); plain program, no MSTest (nothing tests); exit 0 for both cases.
- 2026-12-09 10:11 lane-1: verify ipfs-fetch-content-through-a-gateway-in-csharp: exit 0: ipfs-fetch-content-through-a-gateway-in-csharp: verified
- 2026-12-09 10:11 lane-1: review of ipfs-fetch-content-through-a-gateway-in-csharp: a separate reviewer run started
- 2026-12-09 10:12 lane-1: review of ipfs-fetch-content-through-a-gateway-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:12 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:12 lane-1: verify ipfs-fetch-content-through-a-gateway-in-csharp: exit 0: ipfs-fetch-content-through-a-gateway-in-csharp: verified
- 2026-12-09 10:12 lane-1: gates passed; done
