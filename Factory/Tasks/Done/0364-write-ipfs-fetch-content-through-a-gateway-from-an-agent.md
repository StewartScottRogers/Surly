# Write the recipe ipfs-fetch-content-through-a-gateway-from-an-agent
key: write-ipfs-fetch-content-through-a-gateway-from-an-agent
kind: recipe
recipe: ipfs-fetch-content-through-a-gateway-from-an-agent
depends: [write-ipfs-fetch-content-through-a-gateway]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ipfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `ipfs-fetch-content-through-a-gateway`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ipfs-fetch-content-through-a-gateway` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching ipfs:// Content through a Gateway from an Agent
Place: `Book/parts/04-advanced/chapters/04-interoperability/recipes/ipfs-fetch-content-through-a-gateway-from-an-agent/`
Task, from the reader's side: Your agent fetches ipfs:// content through curl-mcp; you want it to use a gateway that surl-mcp serves, and to see the gateway URL curl really asked for.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ipfs-fetch-content-through-a-gateway-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ipfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py ipfs-fetch-content-through-a-gateway-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ipfs-fetch-content-through-a-gateway-from-an-agent` and `build.py --only ipfs-fetch-content-through-a-gateway-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:08 lane-1: started as author
- 2026-12-09 lane-1 (author): scaffolded and wrote `ipfs-fetch-content-through-a-gateway-from-an-agent`; verify.py against the pinned programs (Surl v0.1.18, Curl v0.4.0-preview.15, .rel/p31): verified, 6 cases (fetch, url_effective, path after identifier, 404 with and without -f, no gateway exit 37). lint 0 findings; build --only clean; plan row is drafted (it already read drafted when I went to set it). Defaults taken: tier advanced, chapter 04-interoperability (as planned); mcp-tools start_server and curl (the curl tool takes raw args, so --ipfs-gateway and -w are passed as arguments); the surl-mcp server holds the content as in-memory files under ipfs/. Review lane still to run.
- 2026-12-09 10:12 lane-1: verify ipfs-fetch-content-through-a-gateway-from-an-agent: exit 0: ipfs-fetch-content-through-a-gateway-from-an-agent: verified
- 2026-12-09 10:12 lane-1: review of ipfs-fetch-content-through-a-gateway-from-an-agent: a separate reviewer run started
- 2026-12-09 10:12 lane-1: review of ipfs-fetch-content-through-a-gateway-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:12 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:13 lane-1: verify ipfs-fetch-content-through-a-gateway-from-an-agent: exit 0: ipfs-fetch-content-through-a-gateway-from-an-agent: verified
- 2026-12-09 10:13 lane-1: gates passed; done
