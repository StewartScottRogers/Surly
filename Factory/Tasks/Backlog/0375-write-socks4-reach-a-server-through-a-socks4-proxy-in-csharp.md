# Write the recipe socks4-reach-a-server-through-a-socks4-proxy-in-csharp
key: write-socks4-reach-a-server-through-a-socks4-proxy-in-csharp
kind: recipe
recipe: socks4-reach-a-server-through-a-socks4-proxy-in-csharp
depends: [write-socks4-reach-a-server-through-a-socks4-proxy]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `socks4` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `socks4-reach-a-server-through-a-socks4-proxy`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `socks4-reach-a-server-through-a-socks4-proxy` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Going through a SOCKS4 Proxy in C#
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/socks4-reach-a-server-through-a-socks4-proxy-in-csharp/`
Task, from the reader's side: Your C# test sends Curl.Api through a SOCKS4 proxy that Surl.Api runs, and checks the proxy saw the connection.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold socks4-reach-a-server-through-a-socks4-proxy-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `socks4` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py socks4-reach-a-server-through-a-socks4-proxy-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py socks4-reach-a-server-through-a-socks4-proxy-in-csharp` and `build.py --only socks4-reach-a-server-through-a-socks4-proxy-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
