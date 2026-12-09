# Write the recipe gophers-serve-a-gopher-menu-over-tls-in-csharp
key: write-gophers-serve-a-gopher-menu-over-tls-in-csharp
kind: recipe
recipe: gophers-serve-a-gopher-menu-over-tls-in-csharp
depends: [write-gophers-serve-a-gopher-menu-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `gophers` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `gophers-serve-a-gopher-menu-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `gophers-serve-a-gopher-menu-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Serving a Gopher Menu over TLS in C#
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/gophers-serve-a-gopher-menu-over-tls-in-csharp/`
Task, from the reader's side: Your C# test starts a gophers:// server with Surl.Api and checks with Curl.Api that a menu item arrives only when the certificate verifies.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold gophers-serve-a-gopher-menu-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `gophers` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py gophers-serve-a-gopher-menu-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py gophers-serve-a-gopher-menu-over-tls-in-csharp` and `build.py --only gophers-serve-a-gopher-menu-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:04 lane-1: started as author
- 2026-12-09 lane-1 (author): scaffolded, wrote program.cs, recipe.yml (4 cases), recipe.adoc. `verify.py` against .rel/p31: verified, all 4 cases pass. lint and build --only clean. Plan row was already `drafted`. Defaults taken: tier/chapter as planned; plain program, no MSTest; no missing-certificate case (Surl.Api throws at start, no exit code). Inbox line added.
- 2026-12-09 10:07 lane-1: verify gophers-serve-a-gopher-menu-over-tls-in-csharp: exit 0: gophers-serve-a-gopher-menu-over-tls-in-csharp: verified
- 2026-12-09 10:07 lane-1: review of gophers-serve-a-gopher-menu-over-tls-in-csharp: a separate reviewer run started
- 2026-12-09 10:08 lane-1: review of gophers-serve-a-gopher-menu-over-tls-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:08 lane-1: verify gophers-serve-a-gopher-menu-over-tls-in-csharp: exit 0: gophers-serve-a-gopher-menu-over-tls-in-csharp: verified
- 2026-12-09 10:08 lane-1: gates passed; done
