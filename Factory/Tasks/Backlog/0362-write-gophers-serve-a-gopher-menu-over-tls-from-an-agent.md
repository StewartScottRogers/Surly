# Write the recipe gophers-serve-a-gopher-menu-over-tls-from-an-agent
key: write-gophers-serve-a-gopher-menu-over-tls-from-an-agent
kind: recipe
recipe: gophers-serve-a-gopher-menu-over-tls-from-an-agent
depends: [write-gophers-serve-a-gopher-menu-over-tls]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `gophers` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `gophers-serve-a-gopher-menu-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `gophers-serve-a-gopher-menu-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Serving a Gopher Menu over TLS from an Agent
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/gophers-serve-a-gopher-menu-over-tls-from-an-agent/`
Task, from the reader's side: Your agent stands up a gophers:// server through surl-mcp and fetches a menu over TLS through curl-mcp, trusting only the certificate you made.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold gophers-serve-a-gopher-menu-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `gophers` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py gophers-serve-a-gopher-menu-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py gophers-serve-a-gopher-menu-over-tls-from-an-agent` and `build.py --only gophers-serve-a-gopher-menu-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
