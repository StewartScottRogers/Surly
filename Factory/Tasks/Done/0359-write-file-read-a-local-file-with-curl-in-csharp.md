# Write the recipe file-read-a-local-file-with-curl-in-csharp
key: write-file-read-a-local-file-with-curl-in-csharp
kind: recipe
recipe: file-read-a-local-file-with-curl-in-csharp
depends: [write-file-read-a-local-file-with-curl]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `file` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `file-read-a-local-file-with-curl`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `file-read-a-local-file-with-curl` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading a Local File with a file:// URL in C#
Place: `Book/parts/01-foundations/chapters/02-fetching-over-the-simpler-protocols/recipes/file-read-a-local-file-with-curl-in-csharp/`
Task, from the reader's side: Your C# test reads a fixture through Curl.Api so that the same code path fetches from a server in production and from a file:// URL on your machine.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold file-read-a-local-file-with-curl-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `file` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py file-read-a-local-file-with-curl-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py file-read-a-local-file-with-curl-in-csharp` and `build.py --only file-read-a-local-file-with-curl-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 12:02 lane-1: started as author
- 2026-12-09 lane-1: author done. Scaffolded, wrote program.cs, recipe.yml (4 cases), recipe.adoc. verify.py: verified (pins .rel/p31). lint 0 findings; build --only clean; plan row drafted; inbox line added. Defaults taken: tier foundations and chapter as planned; protocols [file, http]; plain program, no MSTest; console twin not edited (no back-link yet). No program fault found.
- 2026-12-09 12:07 lane-1: verify file-read-a-local-file-with-curl-in-csharp: exit 0: file-read-a-local-file-with-curl-in-csharp: verified
- 2026-12-09 12:07 lane-1: review of file-read-a-local-file-with-curl-in-csharp: a separate reviewer run started
- 2026-12-09 12:08 lane-1: review of file-read-a-local-file-with-curl-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 12:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 12:10 lane-1: verify file-read-a-local-file-with-curl-in-csharp: exit 0: file-read-a-local-file-with-curl-in-csharp: verified
- 2026-12-09 12:10 lane-1: gates passed; done
