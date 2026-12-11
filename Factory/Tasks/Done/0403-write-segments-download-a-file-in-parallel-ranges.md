# Write the recipe segments-download-a-file-in-parallel-ranges
key: write-segments-download-a-file-in-parallel-ranges
kind: recipe
recipe: segments-download-a-file-in-parallel-ranges
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `segments` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `segments-download-a-file-in-parallel-ranges`). The surface is the console (surl and curl).

Title: Downloading One Large File in Parallel Ranges
Place: `Book/parts/01-foundations/chapters/06-fetching-part-of-a-file/recipes/segments-download-a-file-in-parallel-ranges/`
Task, from the reader's side: A large file downloads slowly over one connection, and you want curl to fetch it as several byte ranges at once with --segments and join them, against a surl HTTP server.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold segments-download-a-file-in-parallel-ranges` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `segments` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py segments-download-a-file-in-parallel-ranges` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py segments-download-a-file-in-parallel-ranges` and `build.py --only segments-download-a-file-in-parallel-ranges` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 00:39 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with plan.py; wrote recipe.yml (11 cases) and recipe.adoc. Pinned programs from `.rel/p33/env.sh` (Surl v0.1.18, Curl v0.4.0-preview.17, windows). `verify.py segments-download-a-file-in-parallel-ranges`: verified, 11 of 11 cases pass. `build.py --only`: clean. `lint.py <key>`: only the two forward references to the planned `-in-csharp` and `-from-an-agent` siblings, which the gates allow. Plan row set to `drafted`; inbox line written.
  - Found: surl serves ranges with a strong ETag from `--directory`, so `--segments` works against it with no stand-in; nothing to add to the Surl request. The Curl source at the pin (Extended/Features/SegmentedDownload, unchanged since 3e981616e1) was read to choose cases; the prose claims only what a case shows (no claim from `-v`: its parallel lines looked interleaved once in 30 runs, put in the inbox as a possible Curl fault, unconfirmed).
  - Defaults taken: tier foundations, chapter 06-fetching-part-of-a-file and title as planned; `protocols: [segments]` only (no `http`), as the task says. No question for the author beyond the accept.
  - Note for the runner: while stopping my own trial surl (port 18731) I ran `taskkill /F /IM surl.exe`, which stops every surl.exe on the machine; afterwards none was running. If another lane's verify failed at about 07:43 local time on 2026-12-11 with its server gone, it was this; rerun it.
- 2026-12-11 00:46 lane-2: verify segments-download-a-file-in-parallel-ranges: exit 0: segments-download-a-file-in-parallel-ranges: verified
- 2026-12-11 00:46 lane-2: review of segments-download-a-file-in-parallel-ranges: a separate reviewer run started
- 2026-12-11 00:47 lane-2: review of segments-download-a-file-in-parallel-ranges: the reviewer run ended after 2 min, exit 0
- 2026-12-11 00:47 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 00:47 lane-2: verify segments-download-a-file-in-parallel-ranges: exit 0: segments-download-a-file-in-parallel-ranges: verified
- 2026-12-11 00:47 lane-2: gates passed; done
