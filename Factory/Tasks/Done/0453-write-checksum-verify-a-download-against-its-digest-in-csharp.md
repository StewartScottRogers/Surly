# Write the recipe checksum-verify-a-download-against-its-digest-in-csharp
key: write-checksum-verify-a-download-against-its-digest-in-csharp
kind: recipe
recipe: checksum-verify-a-download-against-its-digest-in-csharp
depends: [write-checksum-verify-a-download-against-its-digest]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `checksum` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `checksum-verify-a-download-against-its-digest`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `checksum-verify-a-download-against-its-digest` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Verifying a Download against Its SHA-256 in C#
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/checksum-verify-a-download-against-its-digest-in-csharp/`
Task, from the reader's side: Your C# installer verifies each download's SHA-256 through Curl.Api, and its test serves a tampered file from Surl.Api to see it refused.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold checksum-verify-a-download-against-its-digest-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `checksum` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py checksum-verify-a-download-against-its-digest-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py checksum-verify-a-download-against-its-digest-in-csharp` and `build.py --only checksum-verify-a-download-against-its-digest-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:02 lane-1: started as author
- 2026-12-11 lane-1: author run done. Wrote `install-download.cs` (Surl.Api serves from memory, `PutAsync` changes the file; Curl.Api `ExtensionOptions` `new("checksum", digest)`), 5 cases. `lint.py` 0 findings; `verify.py` (`.rel/p34`) **verified** 5 of 5 (solution, upper-case-digest, changed-file-refused, no-algorithm-refused, missing-file); `build.py --only` clean; plan row `drafted`. Findings: a mismatch is `CurlException` code 61 named `BadContentEncoding`; a bad digest form is code 2 `FailedInit` before any transfer; with no `-f` equivalent a 404 page is hashed and refused as 61. No default taken beyond the file name `install-download.cs` and dropping the status-code branch, since a 404 never reaches it. No Surl row (Surl serves files); no Curl fault. Inbox line written.
- 2026-12-11 16:05 lane-1: verify checksum-verify-a-download-against-its-digest-in-csharp: exit 0: checksum-verify-a-download-against-its-digest-in-csharp: verified
- 2026-12-11 16:05 lane-1: review of checksum-verify-a-download-against-its-digest-in-csharp: a separate reviewer run started
- 2026-12-11 16:06 lane-1: review of checksum-verify-a-download-against-its-digest-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 16:06 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 16:06 lane-1: verify checksum-verify-a-download-against-its-digest-in-csharp: exit 0: checksum-verify-a-download-against-its-digest-in-csharp: verified
- 2026-12-11 16:06 lane-1: gates passed; done
