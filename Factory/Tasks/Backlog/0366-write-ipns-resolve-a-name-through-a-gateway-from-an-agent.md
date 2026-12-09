# Write the recipe ipns-resolve-a-name-through-a-gateway-from-an-agent
key: write-ipns-resolve-a-name-through-a-gateway-from-an-agent
kind: recipe
recipe: ipns-resolve-a-name-through-a-gateway-from-an-agent
depends: [write-ipns-resolve-a-name-through-a-gateway]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ipns` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `ipns-resolve-a-name-through-a-gateway`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ipns-resolve-a-name-through-a-gateway` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching an ipns:// Name through a Gateway from an Agent
Place: `Book/parts/04-advanced/chapters/04-interoperability/recipes/ipns-resolve-a-name-through-a-gateway-from-an-agent/`
Task, from the reader's side: Your agent fetches an ipns:// name through curl-mcp from a gateway that surl-mcp serves, then fetches it again after the content behind the name changes.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold ipns-resolve-a-name-through-a-gateway-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `ipns` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py ipns-resolve-a-name-through-a-gateway-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py ipns-resolve-a-name-through-a-gateway-from-an-agent` and `build.py --only ipns-resolve-a-name-through-a-gateway-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
