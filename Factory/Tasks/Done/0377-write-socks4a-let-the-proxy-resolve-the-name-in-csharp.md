# Write the recipe socks4a-let-the-proxy-resolve-the-name-in-csharp
key: write-socks4a-let-the-proxy-resolve-the-name-in-csharp
kind: recipe
recipe: socks4a-let-the-proxy-resolve-the-name-in-csharp
depends: [write-socks4a-let-the-proxy-resolve-the-name]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `socks4a` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `socks4a-let-the-proxy-resolve-the-name`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `socks4a-let-the-proxy-resolve-the-name` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Letting a SOCKS4a Proxy Resolve the Host Name in C#
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/socks4a-let-the-proxy-resolve-the-name-in-csharp/`
Task, from the reader's side: Your C# test shows that Curl.Api through a Surl.Api SOCKS4a proxy reaches a name only the proxy can resolve.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold socks4a-let-the-proxy-resolve-the-name-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `socks4a` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py socks4a-let-the-proxy-resolve-the-name-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py socks4a-let-the-proxy-resolve-the-name-in-csharp` and `build.py --only socks4a-let-the-proxy-resolve-the-name-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:28 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote the recipe (`socks4a.cs`, 3 cases: name sent and resolved by proxy, socks4 sends an address, socks4a cannot use the client's name -> CurlException 97 / 5B HostNotFound). `lint.py` 0 findings; `verify.py` (source .rel/p31/env.sh) verified; `build.py --only` clean. Plan row already `drafted`. Defaults taken: tier advanced, chapter 08-proxies-and-tunnels (as planned); plain program without MSTest (as the socks4/socks5 C# twins). Inbox line added. Console twin does not link back yet (not mine to edit).
- 2026-12-09 10:30 lane-1: verify socks4a-let-the-proxy-resolve-the-name-in-csharp: exit 0: socks4a-let-the-proxy-resolve-the-name-in-csharp: verified
- 2026-12-09 10:30 lane-1: review of socks4a-let-the-proxy-resolve-the-name-in-csharp: a separate reviewer run started
- 2026-12-09 10:31 lane-1: review of socks4a-let-the-proxy-resolve-the-name-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:31 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:31 lane-1: verify socks4a-let-the-proxy-resolve-the-name-in-csharp: exit 0: socks4a-let-the-proxy-resolve-the-name-in-csharp: verified
- 2026-12-09 10:31 lane-1: gates passed; done
