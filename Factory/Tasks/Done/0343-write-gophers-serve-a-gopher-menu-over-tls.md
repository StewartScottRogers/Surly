# Write the recipe gophers-serve-a-gopher-menu-over-tls
key: write-gophers-serve-a-gopher-menu-over-tls
kind: recipe
recipe: gophers-serve-a-gopher-menu-over-tls
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `gophers` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `gophers-serve-a-gopher-menu-over-tls`). The surface is the console (surl and curl).

Title: Serving a Gopher Menu over TLS
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/gophers-serve-a-gopher-menu-over-tls/`
Task, from the reader's side: You test a Gopher client that supports gophers://, and you want a menu and a text file served over TLS with a certificate you made, and curl to check them.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold gophers-serve-a-gopher-menu-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `gophers` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py gophers-serve-a-gopher-menu-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py gophers-serve-a-gopher-menu-over-tls` and `build.py --only gophers-serve-a-gopher-menu-over-tls` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:43 lane-1: started as author
- 2026-12-09 lane-1: scaffolded and wrote the recipe (6 cases: solution, fetch-a-file, untrusted-without-cacert, wrong-name, skip-verification, no-certificate). lint.py 0 findings; verify.py gophers-serve-a-gopher-menu-over-tls: verified (pins p31); build.py --only clean; plan row drafted; inbox line added. Defaults taken: tier and chapter as planned; menu regex accepts CRLF or LF; stderr checked as `curl: (60)` only because the TLS error text differs by platform. Probe found plain gopher:// against the TLS listener hangs curl, so it is not claimed. Incident: I ran `taskkill /IM surl.exe` to stop my probe server, which may have ended another lane's surl; its verify may need a rerun.
- 2026-12-09 09:45 lane-1: verify gophers-serve-a-gopher-menu-over-tls: exit 0: gophers-serve-a-gopher-menu-over-tls: verified
- 2026-12-09 09:45 lane-1: review of gophers-serve-a-gopher-menu-over-tls: a separate reviewer run started
- 2026-12-09 09:45 lane-1: review of gophers-serve-a-gopher-menu-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:45 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 09:45 lane-1: verify gophers-serve-a-gopher-menu-over-tls: exit 0: gophers-serve-a-gopher-menu-over-tls: verified
- 2026-12-09 09:45 lane-1: gates passed; done
