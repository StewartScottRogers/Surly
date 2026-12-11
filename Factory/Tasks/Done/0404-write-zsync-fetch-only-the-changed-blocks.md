# Write the recipe zsync-fetch-only-the-changed-blocks
key: write-zsync-fetch-only-the-changed-blocks
kind: recipe
recipe: zsync-fetch-only-the-changed-blocks
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `zsync` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `zsync-fetch-only-the-changed-blocks`). The surface is the console (surl and curl).

Title: Fetching Only the Changed Blocks of a File
Place: `Book/parts/01-foundations/chapters/06-fetching-part-of-a-file/recipes/zsync-fetch-only-the-changed-blocks/`
Task, from the reader's side: You download a new version of a large file you already have an old copy of, and you want curl to fetch only the changed blocks with --zsync and a .zsync control file.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold zsync-fetch-only-the-changed-blocks` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `zsync` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py zsync-fetch-only-the-changed-blocks` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py zsync-fetch-only-the-changed-blocks` and `build.py --only zsync-fetch-only-the-changed-blocks` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 00:47 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded and wrote the recipe. Behaviour read from Curl's ADR-1092 and ADR-1349 and tried by hand first. Surl serves ranges itself (`--directory`), so no stand-in and no row in the Surl request. The control file for a 64-byte, four-block `notes.txt` is a header fixture plus a `printf` setup line with the block checksums in octal (2 weak bytes and 4 MD4 bytes per block, `Hash-Lengths: 1,2,4`, `Blocksize: 16`; a hand-written MD4 checked against RFC 1320's vectors), so `schema: 2`. Result of `verify.py zsync-fetch-only-the-changed-blocks` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): verified, 12 cases, all pass. `lint.py zsync-fetch-only-the-changed-blocks`: only the two forward references to the planned C# and agent recipes of the triplet (allowed). `build.py --only`: clean. Plan row status: drafted (set by the scaffold). Found: the control file, not the server, decides what is written: a URL whose file differs only in a block the seed already holds is written as the control file describes, exit 0 (no case claims it); a block the seed lacks that differs is exit 61 with nothing written, and a 404 is exit 61 too, both as ADR-1349 says. No Curl fault, no question for the author. Added `curl-adr-1092` and `curl-adr-1349` to the bibliography. Defaults taken: tier, chapter and title as planned; `protocols: [zsync]` only; small block size and hash lengths so the file stays readable. Inbox line written.
- 2026-12-11 00:54 lane-1: verify zsync-fetch-only-the-changed-blocks: exit 0: zsync-fetch-only-the-changed-blocks: verified
- 2026-12-11 00:54 lane-1: review of zsync-fetch-only-the-changed-blocks: a separate reviewer run started
- 2026-12-11 00:57 lane-1: review of zsync-fetch-only-the-changed-blocks: the reviewer run ended after 2 min, exit 0
- 2026-12-11 00:57 lane-1: the reviewer changed notes.txt, notes.txt.zsync, recipe.adoc, site/notes.txt; lint, verify and build again
- 2026-12-11 00:57 lane-1: verify zsync-fetch-only-the-changed-blocks: exit 0: zsync-fetch-only-the-changed-blocks: verified
- 2026-12-11 00:57 lane-1: gates passed; done
