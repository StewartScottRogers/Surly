# Write the recipe resumable-upload-resume-a-broken-upload
key: write-resumable-upload-resume-a-broken-upload
kind: recipe
recipe: resumable-upload-resume-a-broken-upload
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `resumable-upload` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `resumable-upload-resume-a-broken-upload`). The surface is the console (surl and curl).

Title: Resuming an Upload after the Connection Breaks
Place: `Book/parts/02-working-servers/chapters/01-accepting-uploads-and-listing-folders/recipes/resumable-upload-resume-a-broken-upload/`
Task, from the reader's side: Large uploads to your server fail when the connection drops, and you want curl to resume from the server's offset with --resumable-upload instead of starting again.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold resumable-upload-resume-a-broken-upload` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `resumable-upload` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py resumable-upload-resume-a-broken-upload` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py resumable-upload-resume-a-broken-upload` and `build.py --only resumable-upload-resume-a-broken-upload` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 00:57 lane-2: started as author
- 2026-12-11 01:05 planner: the runner (factory.py) died at 00:59:39, the second this task's upload-server.py started, most likely killed by a broad process kill; the agent and its server were stopped, its half-written folder and .tmp-ru/ removed, the plan row set back to planned, and the task returned to Backlog.
- 2026-12-11 01:09 lane-1: started as author
- 2026-12-11 01:40 lane-1 (author): scaffolded with `plan.py scaffold` (plan row now `drafted`); wrote `recipe.yml` (12 cases) and `recipe.adoc`. surl v0.1.18 has no resumable upload server (OPTIONS 405; the draft's creation PUT stored as an empty file, 201 with no Location, curl exit 22, shown in two cases), so the uploads go to `upload-server.py`, a Python standard-library stand-in fixture speaking tus 1.0 (`/tus/`) and the IETF draft (`/draft/`) that keeps 40 of 110 bytes of the first PATCH and resets the connection; the recipe says so and claims only what curl sends and how it resumes. `--resumable-upload` and `--no-resumable-upload` both used for real. `verify.py resumable-upload-resume-a-broken-upload` with `.rel/p33/env.sh`: **verified** (12 of 12, windows). `lint.py resumable-upload-resume-a-broken-upload`: exit 0, two allowed forward references (the C# and agent twins). `build.py --only resumable-upload-resume-a-broken-upload`: clean. Bibliography gained `curl-adr-1103`, `curl-adr-1151`, `curl-adr-1398`. Defaults taken: tier, chapter and title as planned; `protocols: [resumable-upload]`; schema 1; `store/earlier.txt` fixture so surl's `--directory store` exists (surl exits 37 on a missing directory); the stand-in closes the connection after every answer. Found: a Curl fault (on a kept-alive connection the handler's own retry resends a broken PATCH with `Upload-Offset: 0`, the server answers 409 and curl exits 0 with no HEAD), written in the inbox for the planner to file; the recipe makes no claim about it. Surl request item 13 added (a resumable upload server), Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md. Accept line in Factory/Decisions-Inbox.md. Every probe server I started was stopped by its own PID (found from its port); none left running.
- 2026-12-11 01:15 lane-1: verify resumable-upload-resume-a-broken-upload: exit 0: resumable-upload-resume-a-broken-upload: verified
- 2026-12-11 01:15 lane-1: review of resumable-upload-resume-a-broken-upload: a separate reviewer run started
- 2026-12-11 01:17 lane-1: review of resumable-upload-resume-a-broken-upload: the reviewer run ended after 2 min, exit 0
- 2026-12-11 01:17 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 01:17 lane-1: verify resumable-upload-resume-a-broken-upload: exit 0: resumable-upload-resume-a-broken-upload: verified
- 2026-12-11 01:17 lane-1: gates passed; done
