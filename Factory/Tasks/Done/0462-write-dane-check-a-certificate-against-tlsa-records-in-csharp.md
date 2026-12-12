# Write the recipe dane-check-a-certificate-against-tlsa-records-in-csharp
key: write-dane-check-a-certificate-against-tlsa-records-in-csharp
kind: recipe
recipe: dane-check-a-certificate-against-tlsa-records-in-csharp
depends: [write-dane-check-a-certificate-against-tlsa-records]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `dane` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `dane-check-a-certificate-against-tlsa-records`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `dane-check-a-certificate-against-tlsa-records` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Checking a Server Certificate against DANE TLSA Records in C#
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/dane-check-a-certificate-against-tlsa-records-in-csharp/`
Task, from the reader's side: Your C# test checks Curl.Api refuses a server certificate that the domain's TLSA records do not match.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold dane-check-a-certificate-against-tlsa-records-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `dane` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py dane-check-a-certificate-against-tlsa-records-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py dane-check-a-certificate-against-tlsa-records-in-csharp` and `build.py --only dane-check-a-certificate-against-tlsa-records-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:31 lane-2: started as author
- 2026-12-11 author lane: written. Program: Surl.Api hosts HTTPS and dns:// servers, TYPE52 record seeded with Zones.AddZoneAsync, extension option dane via CurlRequest.ExtensionOptions, with CertificateAuthorityFile, VerifyPeer and Network.Resolve. `verify.py` against .rel/p34: verified, 7 of 7 cases (Windows). `lint.py` 0 findings; `build.py --only` clean; plan row drafted; inbox line written. Refusing side only (no local server can sign from the root); said in the recipe. Defaults taken: none. Surl TLSA-by-name gap already in request row 19. Console/agent twins link here only after a revision.
- 2026-12-11 16:43 lane-2: verify dane-check-a-certificate-against-tlsa-records-in-csharp: exit 0: dane-check-a-certificate-against-tlsa-records-in-csharp: verified
- 2026-12-11 16:43 lane-2: review of dane-check-a-certificate-against-tlsa-records-in-csharp: a separate reviewer run started
- 2026-12-11 16:44 lane-2: review of dane-check-a-certificate-against-tlsa-records-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 16:44 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 16:45 lane-2: verify dane-check-a-certificate-against-tlsa-records-in-csharp: exit 0: dane-check-a-certificate-against-tlsa-records-in-csharp: verified
- 2026-12-11 16:45 lane-2: gates passed; done
