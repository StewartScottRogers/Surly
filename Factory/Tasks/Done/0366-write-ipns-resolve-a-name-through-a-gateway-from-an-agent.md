# Write the recipe ipns-resolve-a-name-through-a-gateway-from-an-agent
key: write-ipns-resolve-a-name-through-a-gateway-from-an-agent
kind: recipe
recipe: ipns-resolve-a-name-through-a-gateway-from-an-agent
depends: [write-ipns-resolve-a-name-through-a-gateway]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ipns` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `ipns-resolve-a-name-through-a-gateway`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ipns-resolve-a-name-through-a-gateway` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching an ipns:// Name through a Gateway from an Agent
Place: `Book/parts/04-advanced/chapters/04-interoperability/recipes/ipns-resolve-a-name-through-a-gateway-from-an-agent/`
Task, from the reader's side: Your agent fetches an ipns:// name through curl-mcp from a gateway that surl-mcp serves, then fetches it again after the content behind the name changes.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ipns-resolve-a-name-through-a-gateway-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ipns` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py ipns-resolve-a-name-through-a-gateway-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ipns-resolve-a-name-through-a-gateway-from-an-agent` and `build.py --only ipns-resolve-a-name-through-a-gateway-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:12 lane-1: started as author
- 2026-12-09 lane-1: scaffolded, wrote recipe.yml (6 cases), program.cs, recipe.adoc. `lint.py` 0 findings (after cutting Problem to two sentences); `verify.py` against .rel/p31: verified, all 6 cases pass; `build.py --only` clean. Plan row was already `drafted`. Programs did what the task needs: surl-mcp starts two gateways, curl-mcp rewrites ipns:// via --ipfs-gateway; nothing bent, no program task.
- Defaults taken: tier advanced, chapter 04-interoperability (as planned); two gateways stand for the name changing; no-gateway case depends on the machine having no gateway configured (stated in the prose, as in the ipfs twin). Console twin's See Also lacks a link back here; it is another recipe, so left alone and noted in the inbox. Review lane still to run.
- 2026-12-09 10:14 lane-1: verify ipns-resolve-a-name-through-a-gateway-from-an-agent: exit 0: ipns-resolve-a-name-through-a-gateway-from-an-agent: verified
- 2026-12-09 10:14 lane-1: review of ipns-resolve-a-name-through-a-gateway-from-an-agent: a separate reviewer run started
- 2026-12-09 10:15 lane-1: review of ipns-resolve-a-name-through-a-gateway-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:15 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:16 lane-1: verify ipns-resolve-a-name-through-a-gateway-from-an-agent: exit 0: ipns-resolve-a-name-through-a-gateway-from-an-agent: verified
- 2026-12-09 10:16 lane-1: gates passed; done
