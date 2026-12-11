# Write the recipe cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent
key: write-cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent
kind: recipe
recipe: cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent
depends: [write-cache-dir-reuse-downloads-from-a-disk-cache]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `cache-dir` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `cache-dir-reuse-downloads-from-a-disk-cache`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `cache-dir-reuse-downloads-from-a-disk-cache` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reusing Downloads from a Disk Cache from an Agent
Place: `Book/parts/06-scenarios/chapters/12-directories-names-and-caches/recipes/cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent/`
Task, from the reader's side: Your agent fetches the same reference files again and again, and you want curl-mcp to revalidate them from a disk cache rather than download them again.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `cache-dir` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent` and `build.py --only cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:10 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded and wrote `cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent` (recipe.yml, recipe.adoc, cache-fetch.cs; scaffold program.cs removed). verify.py against .rel/p33 on Windows: **verified**, 7 of 7 cases (solution, revalidate, head-passes-through, not-found-asked-again, under-a-file, changed, written-to-disk). lint.py: 0 blocking findings (one allowed forward reference, the planned C# twin); build.py --only clean; plan row already `drafted`. The programs do what the task needs: surl-mcp serves the file with ETag and Last-Modified and answers 304; no Surl request row, no Curl fault. Default taken: serve the folder `site` with `--directory` (not in-memory `files`) so report.txt keeps its 1 January 2026 date. Default taken: one shared verify folder, so each case uses `cache-<case>` and `changed` (which put_file rewrites) is the last case. Default taken: claims the console twin proves (no Cache-Control from surl, 404 without Last-Modified) are cited to the twin, not restated as this recipe's. Inbox line added for the author's accept.
- 2026-12-11 08:13 lane-2: verify cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent: exit 0: cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent: verified
- 2026-12-11 08:13 lane-2: review of cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent: a separate reviewer run started
- 2026-12-11 08:15 lane-2: review of cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:15 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:15 lane-2: verify cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent: exit 0: cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent: verified
- 2026-12-11 08:15 lane-2: gates passed; done
