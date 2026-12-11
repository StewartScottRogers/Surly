# Write the recipe cache-dir-reuse-downloads-from-a-disk-cache
key: write-cache-dir-reuse-downloads-from-a-disk-cache
kind: recipe
recipe: cache-dir-reuse-downloads-from-a-disk-cache
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `cache-dir` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `cache-dir-reuse-downloads-from-a-disk-cache`). The surface is the console (surl and curl).

Title: Reusing Downloads from a Disk Cache
Place: `Book/parts/06-scenarios/chapters/12-directories-names-and-caches/recipes/cache-dir-reuse-downloads-from-a-disk-cache/`
Task, from the reader's side: Your script fetches the same files on every run, and you want curl to keep them in a cache with --cache-dir and revalidate them with ETag and Last-Modified instead of downloading them again.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold cache-dir-reuse-downloads-from-a-disk-cache` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `cache-dir` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py cache-dir-reuse-downloads-from-a-disk-cache` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py cache-dir-reuse-downloads-from-a-disk-cache` and `build.py --only cache-dir-reuse-downloads-from-a-disk-cache` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 01:24 lane-1: started as author
- 2026-12-11 01:50 lane-1 (author): scaffolded and written; 15 cases. Probed first: surl --directory sends ETag and Last-Modified and answers If-None-Match with 304, so no stand-in is needed and no Surl request row was added. surl sends no Cache-Control, so curl's freshness is RFC 9111's heuristic (ADR-1020: a tenth of Date minus Last-Modified); setup `touch -t 202601010000 site/report.txt` makes the fresh-from-disk cases deterministic, and revalidation is driven by the request header Cache-Control: no-cache instead of waiting for staleness (timing-dependent). Shown: store (one 64-hex .entry), fresh hit with %{num_connects} 0, no-cache sends If-None-Match and If-Modified-Since, 304 written as the stored 200, a changed file hidden by a fresh copy, no-cache gets the new 200 and stores it, -I always connects, a 404 without Last-Modified is asked again each time, a cache folder under a file is exit 2. verify.py cache-dir-reuse-downloads-from-a-disk-cache (source .rel/p33/env.sh, windows): verified, 15 of 15. lint.py: clean but for the two allowed forward references (the -in-csharp and -from-an-agent siblings). build.py --only: clean. Plan row status: drafted. Bibliography: curl-adr-1020, curl-adr-1069, curl-adr-1427 added. Defaults taken: tier, chapter and title as planned; protocols [cache-dir] only. No Curl fault found. Inbox line written. Review lane still to run.
- 2026-12-11 01:29 lane-1: verify cache-dir-reuse-downloads-from-a-disk-cache: exit 0: cache-dir-reuse-downloads-from-a-disk-cache: verified
- 2026-12-11 01:29 lane-1: review of cache-dir-reuse-downloads-from-a-disk-cache: a separate reviewer run started
- 2026-12-11 01:31 lane-1: review of cache-dir-reuse-downloads-from-a-disk-cache: the reviewer run ended after 1 min, exit 0
- 2026-12-11 01:31 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 01:31 lane-1: verify cache-dir-reuse-downloads-from-a-disk-cache: exit 0: cache-dir-reuse-downloads-from-a-disk-cache: verified
- 2026-12-11 01:31 lane-1: gates passed; done
