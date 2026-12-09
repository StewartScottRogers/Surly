# Write the recipe gophers-serve-a-gopher-menu-over-tls
key: write-gophers-serve-a-gopher-menu-over-tls
kind: recipe
recipe: gophers-serve-a-gopher-menu-over-tls
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `gophers` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `gophers-serve-a-gopher-menu-over-tls`). The surface is the console (surl and curl).

Title: Serving a Gopher Menu over TLS
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/gophers-serve-a-gopher-menu-over-tls/`
Task, from the reader's side: You test a Gopher client that supports gophers://, and you want a menu and a text file served over TLS with a certificate you made, and curl to check them.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold gophers-serve-a-gopher-menu-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `gophers` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py gophers-serve-a-gopher-menu-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py gophers-serve-a-gopher-menu-over-tls` and `build.py --only gophers-serve-a-gopher-menu-over-tls` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
