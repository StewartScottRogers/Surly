# Write the recipe socks4-reach-a-server-through-a-socks4-proxy-in-csharp
key: write-socks4-reach-a-server-through-a-socks4-proxy-in-csharp
kind: recipe
recipe: socks4-reach-a-server-through-a-socks4-proxy-in-csharp
depends: [write-socks4-reach-a-server-through-a-socks4-proxy]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `socks4` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `socks4-reach-a-server-through-a-socks4-proxy`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `socks4-reach-a-server-through-a-socks4-proxy` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Going through a SOCKS4 Proxy in C#
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/socks4-reach-a-server-through-a-socks4-proxy-in-csharp/`
Task, from the reader's side: Your C# test sends Curl.Api through a SOCKS4 proxy that Surl.Api runs, and checks the proxy saw the connection.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold socks4-reach-a-server-through-a-socks4-proxy-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `socks4` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py socks4-reach-a-server-through-a-socks4-proxy-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py socks4-reach-a-server-through-a-socks4-proxy-in-csharp` and `build.py --only socks4-reach-a-server-through-a-socks4-proxy-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:23 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded, wrote socks4.cs (replacing program.cs), recipe.yml (5 cases) and recipe.adoc, modelled on the socks5 C# twin. `verify.py` (source .rel/p31/env.sh): verified. `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. Defaults taken: tier advanced, chapter 08-proxies-and-tunnels (as planned); plain program, no MSTest (as the socks5 twin); protocols `[socks4, http]`. Found: Curl.Api names `0.0.0.0:0` in the 5B exception text, so cases match only the `(91)` ending. Console twin does not link back in See Also (another recipe, not edited). Inbox line written.
- 2026-12-09 10:26 lane-1: verify socks4-reach-a-server-through-a-socks4-proxy-in-csharp: exit 0: socks4-reach-a-server-through-a-socks4-proxy-in-csharp: verified
- 2026-12-09 10:26 lane-1: review of socks4-reach-a-server-through-a-socks4-proxy-in-csharp: a separate reviewer run started
- 2026-12-09 10:27 lane-1: review of socks4-reach-a-server-through-a-socks4-proxy-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:27 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:28 lane-1: verify socks4-reach-a-server-through-a-socks4-proxy-in-csharp: exit 0: socks4-reach-a-server-through-a-socks4-proxy-in-csharp: verified
- 2026-12-09 10:28 lane-1: gates passed; done
