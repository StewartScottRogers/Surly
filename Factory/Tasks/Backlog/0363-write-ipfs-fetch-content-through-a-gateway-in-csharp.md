# Write the recipe ipfs-fetch-content-through-a-gateway-in-csharp
key: write-ipfs-fetch-content-through-a-gateway-in-csharp
kind: recipe
recipe: ipfs-fetch-content-through-a-gateway-in-csharp
depends: [write-ipfs-fetch-content-through-a-gateway]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ipfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `ipfs-fetch-content-through-a-gateway`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `ipfs-fetch-content-through-a-gateway` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching ipfs:// Content through a Gateway in C#
Place: `Book/parts/04-advanced/chapters/04-interoperability/recipes/ipfs-fetch-content-through-a-gateway-in-csharp/`
Task, from the reader's side: Your C# code fetches ipfs:// content with Curl.Api; in its test you serve the content from a Surl.Api gateway and point curl at it.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold ipfs-fetch-content-through-a-gateway-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `ipfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py ipfs-fetch-content-through-a-gateway-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py ipfs-fetch-content-through-a-gateway-in-csharp` and `build.py --only ipfs-fetch-content-through-a-gateway-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
