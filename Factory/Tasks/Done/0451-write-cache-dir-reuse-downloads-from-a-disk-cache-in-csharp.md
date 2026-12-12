# Write the recipe cache-dir-reuse-downloads-from-a-disk-cache-in-csharp
key: write-cache-dir-reuse-downloads-from-a-disk-cache-in-csharp
kind: recipe
recipe: cache-dir-reuse-downloads-from-a-disk-cache-in-csharp
depends: [write-cache-dir-reuse-downloads-from-a-disk-cache]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `cache-dir` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `cache-dir-reuse-downloads-from-a-disk-cache`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `cache-dir-reuse-downloads-from-a-disk-cache` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reusing Downloads from a Disk Cache in C#
Place: `Book/parts/06-scenarios/chapters/12-directories-names-and-caches/recipes/cache-dir-reuse-downloads-from-a-disk-cache-in-csharp/`
Task, from the reader's side: Your C# test checks that a second fetch through Curl.Api with a cache directory is answered 304 Not Modified by a Surl.Api server and served from disk.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold cache-dir-reuse-downloads-from-a-disk-cache-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `cache-dir` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py cache-dir-reuse-downloads-from-a-disk-cache-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py cache-dir-reuse-downloads-from-a-disk-cache-in-csharp` and `build.py --only cache-dir-reuse-downloads-from-a-disk-cache-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 15:53 lane-2: started as author
- 2026-12-11 lane-2: drafted `cache-dir-reuse-downloads-from-a-disk-cache-in-csharp` (06-scenarios/12-directories-names-and-caches, `cache-fetch.cs`). `lint.py` 0 findings; `build.py --only` clean; `verify.py` against Surl 0.1.18 and Curl 0.4.0-preview.19 (`.rel/p34`, windows): **verified**, 4 of 4 cases. `cache-dir` is `CurlRequest.ExtensionOptions` `new("cache-dir", folder)`; surl serves `--directory` (via `AdditionalArguments`) with the file dated 1 Jan 2026, `RecordExchanges` shows each answer's status line. Claimed: second fetch served from disk (no new answer, one `.entry`); `Cache-Control: no-cache` gets 304 and the caller still sees 200 and the body; a changed file gets 200; no option stores nothing. Surl has what the feature needs, so no row in the Surl request; no Curl fault found. Defaults taken: schema 2, tier scenarios as planned; `-H` left out of `curl-options` (the program sets a header through `CurlRequest.Headers`, not the command line); `https`, `HEAD`, 404 and the uncreatable folder not tried here, said so in the Discussion. Review lane still to run.
- 2026-12-11 15:59 lane-2: verify cache-dir-reuse-downloads-from-a-disk-cache-in-csharp: exit 0: cache-dir-reuse-downloads-from-a-disk-cache-in-csharp: verified
- 2026-12-11 15:59 lane-2: review of cache-dir-reuse-downloads-from-a-disk-cache-in-csharp: a separate reviewer run started
- 2026-12-11 16:02 lane-2: review of cache-dir-reuse-downloads-from-a-disk-cache-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-11 16:02 lane-2: the reviewer changed cache-fetch.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 16:02 lane-2: verify cache-dir-reuse-downloads-from-a-disk-cache-in-csharp: exit 0: cache-dir-reuse-downloads-from-a-disk-cache-in-csharp: verified
- 2026-12-11 16:02 lane-2: gates passed; done
