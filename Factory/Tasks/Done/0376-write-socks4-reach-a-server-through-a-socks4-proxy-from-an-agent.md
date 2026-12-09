# Write the recipe socks4-reach-a-server-through-a-socks4-proxy-from-an-agent
key: write-socks4-reach-a-server-through-a-socks4-proxy-from-an-agent
kind: recipe
recipe: socks4-reach-a-server-through-a-socks4-proxy-from-an-agent
depends: [write-socks4-reach-a-server-through-a-socks4-proxy]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `socks4` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `socks4-reach-a-server-through-a-socks4-proxy`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `socks4-reach-a-server-through-a-socks4-proxy` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Going through a SOCKS4 Proxy from an Agent
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/socks4-reach-a-server-through-a-socks4-proxy-from-an-agent/`
Task, from the reader's side: Your agent fetches a page through a SOCKS4 proxy that surl-mcp runs, using curl-mcp, and reports which address the proxy connected to.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold socks4-reach-a-server-through-a-socks4-proxy-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `socks4` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py socks4-reach-a-server-through-a-socks4-proxy-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py socks4-reach-a-server-through-a-socks4-proxy-from-an-agent` and `build.py --only socks4-reach-a-server-through-a-socks4-proxy-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:26 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote the recipe (socks.cs, 6 cases, protocols [socks4, http]). `verify.py` (source .rel/p31/env.sh): verified. `lint.py` 0 findings; `build.py --only` clean; plan row already `drafted`. Defaults taken: tier advanced, chapter 08-proxies-and-tunnels (as planned). Found: curl-mcp `transfer` reports a refused SOCKS4 request as `connection to 0.0.0.0:0. (91)` rather than the real address (the socks5 agent recipe shows the same text); the two refusal cases match the line with a wildcard instead of pinning it, and the question is in Decisions-Inbox.md (decision-pending: whether to file a Curl program task). Line added to Decisions-Inbox.md.
- 2026-12-09 10:28 lane-1: verify socks4-reach-a-server-through-a-socks4-proxy-from-an-agent: exit 0: socks4-reach-a-server-through-a-socks4-proxy-from-an-agent: verified
- 2026-12-09 10:28 lane-1: review of socks4-reach-a-server-through-a-socks4-proxy-from-an-agent: a separate reviewer run started
- 2026-12-09 10:29 lane-1: review of socks4-reach-a-server-through-a-socks4-proxy-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:29 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:29 lane-1: verify socks4-reach-a-server-through-a-socks4-proxy-from-an-agent: exit 0: socks4-reach-a-server-through-a-socks4-proxy-from-an-agent: verified
- 2026-12-09 10:29 lane-1: gates passed; done
