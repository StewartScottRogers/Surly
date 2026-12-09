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
- 2026-12-09 09:41 lane-1: started as author
- 2026-12-09 lane-1 author: PARKED, no recipe written, no Acceptance box ticked (decision-pending). Found with the pinned programs (Curl v0.4.0-preview.15, `.rel/p31`, windows): `curl file://` works (`file:///C:/.../data/hello.txt` exit 0 and prints the file; a missing file exit 37; a folder prints its listing; `file://localhost/...` also works; `-I` gives Content-Length, Accept-ranges, Last-Modified). But the URL must be absolute, and a case runs in a temp folder whose path differs per run and platform (and has a space on this machine, which curl refuses unless written `%20`, exit 3). `recipe.yml` has no placeholder for that folder (only `{{port}}`s and `{{null}}`), and `file` is client-only (surl has no `file://` listener), so a recipe with no server still needs it.
  - Default taken: schema cannot express it, so do not improvise in the prose or with shell tricks (`$PWD`, `%CD%` differ per shell). Parked; wrote factory task 0381 proposing a `{{dir}}` placeholder. When it ships, put 0342 back in Backlog. Scaffold folder removed and plan row restored to `planned` (the scaffold had set `drafted`). `lint`, `verify` and `build` not run: no recipe exists.

- 2026-12-09 09:43 lane-1: verify file-read-a-local-file-with-curl: exit 0: (no output)
- 2026-12-09 09:43 lane-1: failed (before ADR-0025): gate build_one: python3 Book/build/build.py --only file-read-a-local-file-with-curl exited 1 --only: no recipe named file-read-a-local-file-with-curl 
- 2026-12-09 11:09 planner (interactive): ready again. Task 0381 added `{{dir}}` (ADR-0025): write `curl "file://{{dir}}/data/hello.txt"`, quoted. The two failures above were from before it existed; the try count starts again.
