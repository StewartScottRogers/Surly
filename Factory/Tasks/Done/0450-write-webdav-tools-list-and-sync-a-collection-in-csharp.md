# Write the recipe webdav-tools-list-and-sync-a-collection-in-csharp
key: write-webdav-tools-list-and-sync-a-collection-in-csharp
kind: recipe
recipe: webdav-tools-list-and-sync-a-collection-in-csharp
depends: [write-webdav-tools-list-and-sync-a-collection]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `webdav-tools` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `webdav-tools-list-and-sync-a-collection`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `webdav-tools-list-and-sync-a-collection` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Listing and Syncing a WebDAV Folder in C#
Place: `Book/parts/02-working-servers/chapters/01-accepting-uploads-and-listing-folders/recipes/webdav-tools-list-and-sync-a-collection-in-csharp/`
Task, from the reader's side: Your C# job mirrors a WebDAV folder tree through Curl.Api, and its test checks the local copy matches the server's.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold webdav-tools-list-and-sync-a-collection-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `webdav-tools` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py webdav-tools-list-and-sync-a-collection-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py webdav-tools-list-and-sync-a-collection-in-csharp` and `build.py --only webdav-tools-list-and-sync-a-collection-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 15:50 lane-1: started as author
- 2026-12-11 lane-1 author: wrote `webdav-tools-list-and-sync-a-collection-in-csharp` (scaffolded; `mirror-a-folder.cs`, an MSTest class, 9 tests; fixtures copied from the console twin incl. `dav-server.py`). `verify.py` against `.rel/p34` (Surl 0.1.18, Curl.Api 0.4.0-preview.19, windows): **verified**, 9 of 9. `lint.py` 0 findings; `build.py --only` clean; plan row status `drafted`. Found: with `ExtensionOptions`, `webdav-list`/`webdav-sync` output is the response body; sync with a relative or absolute folder works; failures throw `CurlException` 22, 8 and 2 as the console exit codes. Surl.Api answers PROPFIND 501 (needs `AllowAnonymous = true` else 401). Defaults taken: (1) `[ModuleInitializer]` records the start folder because the MSTest host changes the working directory (as the sigstore recipe does); (2) case `timeout: 300` for the first build; (3) no Surl request row, since row 14 of `Completed/2026-12-10T2320-Surl-bug-report.md` already covers this recipe. No Curl fault. Only Windows outputs have been run. Inbox line written.
- 2026-12-11 16:12 lane-1: verify webdav-tools-list-and-sync-a-collection-in-csharp: exit 0: webdav-tools-list-and-sync-a-collection-in-csharp: verified
- 2026-12-11 16:12 lane-1: review of webdav-tools-list-and-sync-a-collection-in-csharp: a separate reviewer run started
- 2026-12-11 16:13 lane-1: review of webdav-tools-list-and-sync-a-collection-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 16:13 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 16:13 lane-1: verify webdav-tools-list-and-sync-a-collection-in-csharp: exit 0: webdav-tools-list-and-sync-a-collection-in-csharp: verified
- 2026-12-11 16:13 lane-1: gates passed; done
