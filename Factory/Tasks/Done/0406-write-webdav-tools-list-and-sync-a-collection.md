# Write the recipe webdav-tools-list-and-sync-a-collection
key: write-webdav-tools-list-and-sync-a-collection
kind: recipe
recipe: webdav-tools-list-and-sync-a-collection
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `webdav-tools` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `webdav-tools-list-and-sync-a-collection`). The surface is the console (surl and curl).

Title: Listing and Syncing a WebDAV Folder
Place: `Book/parts/02-working-servers/chapters/01-accepting-uploads-and-listing-folders/recipes/webdav-tools-list-and-sync-a-collection/`
Task, from the reader's side: Your files live on a WebDAV server, and you want to list a folder with --webdav-list and mirror its tree into a local folder with --webdav-sync.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold webdav-tools-list-and-sync-a-collection` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `webdav-tools` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py webdav-tools-list-and-sync-a-collection` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py webdav-tools-list-and-sync-a-collection` and `build.py --only webdav-tools-list-and-sync-a-collection` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 01:17 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (18 cases) and `recipe.adoc`. Surl v0.1.18 has no WebDAV server (PROPFIND answered 501, a case), so the collection is `dav-server.py`, a Python standard-library stand-in made as a fixture, serving `share/` with one fixed last-modified time; the recipe says so. surl serves its own `site/`: it keeps state (`.surl/`) in the folder it serves, which showed up in the stand-in's listing when they shared `share/`. Found: a same-length local file newer than the server's time is kept as `current`, only an older one is refetched; ADR-1164 does not say which, so the recipe follows the program (two cases) and the question is in the inbox (not filed as a fault). Sync lines use the platform's separator, matched with `[\\/]`. `verify.py webdav-tools-list-and-sync-a-collection` (source `.rel/p33/env.sh`, windows): **verified**, 18 of 18. `lint.py webdav-tools-list-and-sync-a-collection`: exit 0, 2 findings, both forward references to the C# and agent twins (allowed). `build.py --only webdav-tools-list-and-sync-a-collection`: clean. Plan row status: `drafted`. Bibliography: added `curl-adr-1164`. Surl request: row and section 14 added (a read-only WebDAV view). Inbox: the proposed line and the newer-file question. Defaults taken: tier working-servers, chapter 01-accepting-uploads-and-listing-folders and title as planned; `protocols: [webdav-tools]`; schema 1; stand-in server in place of surl (task's written instruction). No Curl fault found.
- 2026-12-11 01:22 lane-2: verify webdav-tools-list-and-sync-a-collection: exit 0: webdav-tools-list-and-sync-a-collection: verified
- 2026-12-11 01:22 lane-2: review of webdav-tools-list-and-sync-a-collection: a separate reviewer run started
- 2026-12-11 01:24 lane-2: review of webdav-tools-list-and-sync-a-collection: the reviewer run ended after 2 min, exit 0
- 2026-12-11 01:24 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 01:24 lane-2: verify webdav-tools-list-and-sync-a-collection: exit 0: webdav-tools-list-and-sync-a-collection: verified
- 2026-12-11 01:24 lane-2: gates passed; done
