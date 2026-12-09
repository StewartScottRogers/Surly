# Write the recipe file-read-a-local-file-with-curl
key: write-file-read-a-local-file-with-curl
kind: recipe
recipe: file-read-a-local-file-with-curl
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `file` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `file-read-a-local-file-with-curl`). The surface is the console (surl and curl).

Title: Reading a Local File with a file:// URL
Place: `Book/parts/01-foundations/chapters/02-fetching-over-the-simpler-protocols/recipes/file-read-a-local-file-with-curl/`
Task, from the reader's side: Your script fetches its inputs with curl, and in a test you want one of them to come from a file on disk instead of a server, without changing the script's shape.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold file-read-a-local-file-with-curl` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `file` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py file-read-a-local-file-with-curl` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py file-read-a-local-file-with-curl` and `build.py --only file-read-a-local-file-with-curl` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
