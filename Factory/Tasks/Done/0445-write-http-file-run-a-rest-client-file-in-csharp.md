# Write the recipe http-file-run-a-rest-client-file-in-csharp
key: write-http-file-run-a-rest-client-file-in-csharp
kind: recipe
recipe: http-file-run-a-rest-client-file-in-csharp
depends: [write-http-file-run-a-rest-client-file]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `http-file` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `http-file-run-a-rest-client-file`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `http-file-run-a-rest-client-file` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Running a .http File from the Command Line in C#
Place: `Book/parts/06-scenarios/chapters/10-running-in-ci-and-scripts/recipes/http-file-run-a-rest-client-file-in-csharp/`
Task, from the reader's side: Your C# test runs the requests in your repository's .http file through Curl.Api against a Surl.Api server, so the file cannot drift from the API.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold http-file-run-a-rest-client-file-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `http-file` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py http-file-run-a-rest-client-file-in-csharp` was run against the pinned programs (source `.rel/p35/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py http-file-run-a-rest-client-file-in-csharp` and `build.py --only http-file-run-a-rest-client-file-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 15:36 lane-2: started as author
- 2026-12-11 lane-2: parked, no recipe written. Run against `.rel/p34` (Curl.Api 0.4.0-preview.19): `new CurlRequest(...) { ExtensionOptions = [new("http-file","requests.http"), new("http-env","ci")] }` throws `CurlException` 2 `FailedInit`: "option --http-file: rewrites the command line and cannot be set on a request" (Curl ADR-1625: argument expanders such as `--http-file` and `--openapi` are refused on a request). Curl.Api has no other way to run a .http file, so the task cannot be met honestly; building the requests by hand would test the recipe's own parser. Scaffold folder removed; `verify.py`, `lint.py` and `build.py` not run (nothing to run); plan row stays `planned`. Default taken: park, inbox the question and the Curl fault for the planner (Surl side needs no request row). Acceptance boxes left unticked except the finding recorded here and the inbox line.
- 2026-12-11 15:42 lane-2: verify http-file-run-a-rest-client-file-in-csharp: exit 0: (no output)
- 2026-12-11 15:42 lane-2: failed (before the preview.20 re-pin): gate build_one: python3 Book/build/build.py --only http-file-run-a-rest-client-file-in-csharp exited 1 --only: no recipe named http-file-run-a-rest-client-file-in-csharp 
- 2026-12-11 15:42 lane-1: started as author
- 2026-12-11 lane-1: parked again, no recipe written. Same pin (`.rel/p34`, Curl.Api 0.4.0-preview.19) and same finding as the lane-2 entry above: `ExtensionOptions` refuses `http-file` (an argument expander, Curl ADR-1625), so Curl.Api cannot run a .http file; a hand-built request list would test the recipe's own parser. No scaffold folder, so `verify.py`, `lint.py` and `build.py --only` had nothing to run (the gate failure above is that: no recipe folder). Plan row stays `planned`. Default taken: park. The question and the Curl fault are already in `Factory/Decisions-Inbox.md` (the 0445 line); no Surl request row needed. Back to Backlog when a Curl.Api release lets a request run a .http file.
- 2026-12-11 15:44 lane-1: verify http-file-run-a-rest-client-file-in-csharp: exit 0: (no output)
- 2026-12-11 15:44 lane-1: failed (before the preview.20 re-pin): gate build_one: python3 Book/build/build.py --only http-file-run-a-rest-client-file-in-csharp exited 1 --only: no recipe named http-file-run-a-rest-client-file-in-csharp 
- 2026-12-11 15:44 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-11 17:25 planner: filed with Curl: Documentation/Bug-Reports/2026-12-11T1720-Curl-bug-report.md. Stays parked until a Curl.Api release has it; then back to Backlog with fresh tries.
- 2026-12-11 23:30 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.20 (`.rel/p35`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.20 has `CurlRequest.FromHttpFile(path, environment)`, returning `IReadOnlyList<CurlRequest>` built by the console's own expander, with refusals as `CurlException` (BL-6734, Curl ADR-1630).
- 2026-12-11 23:31 lane-1: started as author
- 2026-12-11 lane-1: written against `.rel/p35` (Curl.Api 0.4.0-preview.20). `CurlRequest.FromHttpFile` works; in-process Surl.Api server needed an account and `AllowPlaintextAuthentication` for the PUT (first runs gave 401/403), fixed in the program. `verify.py`: verified (6 cases). `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`; inbox line replaced. Defaults taken: Basic login instead of the console twin's bearer token (Surl.Api has accounts, no bare token); the PUT status is not claimed (no case); the claim that `--http-file` is refused as an extension option was dropped from the prose (no case).
- 2026-12-11 23:40 lane-1: verify http-file-run-a-rest-client-file-in-csharp: exit 0: http-file-run-a-rest-client-file-in-csharp: verified
- 2026-12-11 23:40 lane-1: review of http-file-run-a-rest-client-file-in-csharp: a separate reviewer run started
- 2026-12-11 23:41 lane-1: review of http-file-run-a-rest-client-file-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 23:41 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 23:41 lane-1: verify http-file-run-a-rest-client-file-in-csharp: exit 0: http-file-run-a-rest-client-file-in-csharp: verified
- 2026-12-11 23:41 lane-1: gates passed; done
