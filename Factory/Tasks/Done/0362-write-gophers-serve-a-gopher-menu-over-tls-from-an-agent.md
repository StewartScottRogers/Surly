# Write the recipe gophers-serve-a-gopher-menu-over-tls-from-an-agent
key: write-gophers-serve-a-gopher-menu-over-tls-from-an-agent
kind: recipe
recipe: gophers-serve-a-gopher-menu-over-tls-from-an-agent
depends: [write-gophers-serve-a-gopher-menu-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `gophers` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `gophers-serve-a-gopher-menu-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `gophers-serve-a-gopher-menu-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Serving a Gopher Menu over TLS from an Agent
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/gophers-serve-a-gopher-menu-over-tls-from-an-agent/`
Task, from the reader's side: Your agent stands up a gophers:// server through surl-mcp and fetches a menu over TLS through curl-mcp, trusting only the certificate you made.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold gophers-serve-a-gopher-menu-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `gophers` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py gophers-serve-a-gopher-menu-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py gophers-serve-a-gopher-menu-over-tls-from-an-agent` and `build.py --only gophers-serve-a-gopher-menu-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:06 lane-1: started as author
- 2026-12-09 lane-1 author: wrote program.cs, recipe.yml (4 cases), recipe.adoc. verify.py: verified (solution, untrusted, wrong-name, skip-verification) against .rel/p31. lint.py 0 findings; build.py --only clean. Plan row already drafted. Defaults taken: tier secure-servers, chapter 02-serving-over-tls (as planned); refusals asserted as tool error exit 1 only. Not done: twin's See Also does not link here (another recipe's file, not mine to edit). Inbox line appended.
- 2026-12-09 10:09 lane-1: verify gophers-serve-a-gopher-menu-over-tls-from-an-agent: exit 0: gophers-serve-a-gopher-menu-over-tls-from-an-agent: verified
- 2026-12-09 10:09 lane-1: review of gophers-serve-a-gopher-menu-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-09 10:10 lane-1: review of gophers-serve-a-gopher-menu-over-tls-from-an-agent: the reviewer run ended after 0 min, exit 0
- 2026-12-09 10:10 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:10 lane-1: verify gophers-serve-a-gopher-menu-over-tls-from-an-agent: exit 0: gophers-serve-a-gopher-menu-over-tls-from-an-agent: verified
- 2026-12-09 10:10 lane-1: gates passed; done
