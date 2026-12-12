# Write the recipe diagnostic-log-write-curls-own-log-in-csharp
key: write-diagnostic-log-write-curls-own-log-in-csharp
kind: recipe
recipe: diagnostic-log-write-curls-own-log-in-csharp
depends: [write-diagnostic-log-write-curls-own-log]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `diagnostic-log` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `diagnostic-log-write-curls-own-log`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `diagnostic-log-write-curls-own-log` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Writing Curl's Own Diagnostic Log in C#
Place: `Book/parts/01-foundations/chapters/08-finding-out-why-a-fetch-failed/recipes/diagnostic-log-write-curls-own-log-in-csharp/`
Task, from the reader's side: Your C# test turns on Curl.Api's diagnostic log at debug level and keeps the file when a transfer fails.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold diagnostic-log-write-curls-own-log-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `diagnostic-log` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py diagnostic-log-write-curls-own-log-in-csharp` was run against the pinned programs (source `.rel/p35/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py diagnostic-log-write-curls-own-log-in-csharp` and `build.py --only diagnostic-log-write-curls-own-log-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:45 lane-1: started as author
- 2026-12-11 lane-1 (author): parked, decision-pending, no recipe. Probed Curl.Api 0.4.0-preview.19 (`.rel/p34`) with a file-based app: `CurlRequest.ExtensionOptions` `log-level`, `log-file`, `diagnostic-log`, `log` each throw `CurlException` `FailedInit`, "option --X: is unknown"; the XML documentation lists no log member, and `CurlRequest.Debug` is the `-v` trace, not this feature. Defaults taken: park rather than bend the recipe (claiming a log the API cannot write); scaffold removed; plan row left `planned`; `verify.py`, `lint.py`, `build.py` not run (no recipe). Curl fault and question are in `Factory/Decisions-Inbox.md`. Acceptance box 4 met; the rest wait on a Curl.Api release with a log option.
- 2026-12-11 16:48 lane-1: verify diagnostic-log-write-curls-own-log-in-csharp: exit 0: (no output)
- 2026-12-11 16:48 lane-1: failed (before the preview.20 re-pin): gate build_one: python3 Book/build/build.py --only diagnostic-log-write-curls-own-log-in-csharp exited 1 --only: no recipe named diagnostic-log-write-curls-own-log-in-csharp 
- 2026-12-11 16:48 lane-2: started as author
- 2026-12-11 lane-2 (author): parked again, decision-pending, no recipe. Pins unchanged (`.rel/p34`, Curl.Api 0.4.0-preview.19); lane-1's probe stands: `CurlRequest.ExtensionOptions` refuses `log-level`/`log-file` (`FailedInit`, "option is unknown"), and the public API has no log member (`CurlRequest.Debug` is the `-v` trace). No scaffold made, so `verify.py`, `lint.py` and `build.py --only` have nothing to run (lane-1's "verify exit 0, no output" and the build "no recipe named" failure are the same fact). Default taken: park, not bend the recipe. Plan row stays `planned`. The Curl fault and question are already in `Factory/Decisions-Inbox.md` (line 275, 0465); not repeated. Only acceptance box 4 met; the rest wait on a Curl.Api release with a log option.
- 2026-12-11 16:49 lane-2: verify diagnostic-log-write-curls-own-log-in-csharp: exit 0: (no output)
- 2026-12-11 16:49 lane-2: failed (before the preview.20 re-pin): gate build_one: python3 Book/build/build.py --only diagnostic-log-write-curls-own-log-in-csharp exited 1 --only: no recipe named diagnostic-log-write-curls-own-log-in-csharp 
- 2026-12-11 16:49 lane-2: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-11 17:25 planner: filed with Curl: Documentation/Bug-Reports/2026-12-11T1720-Curl-bug-report.md. Stays parked until a Curl.Api release has it; then back to Backlog with fresh tries.
- 2026-12-11 23:30 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.20 (`.rel/p35`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.20 has `CurlClientOptions.LogLevel` and `LogFile`, turning on the diagnostic log per client (BL-6733, Curl ADR-1631).
- 2026-12-11 23:41 lane-2: started as author
- 2026-12-11 lane-2 (author): written. Scaffolded, `program.cs` + `recipe.yml` (8 cases) + `recipe.adoc`; `verify.py` against `.rel/p35` (Curl.Api 0.4.0-preview.20, Surl.Api 0.1.18): verified; `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. Defaults taken: no `debug` level (CurlLogLevel has none; console twin shows the command line refuses it), the log's 404 shows a reply line and no failure line, the failing transfer is the stopped server (code 7). Inbox line added.
- 2026-12-11 23:45 lane-2: verify diagnostic-log-write-curls-own-log-in-csharp: exit 0: diagnostic-log-write-curls-own-log-in-csharp: verified
- 2026-12-11 23:45 lane-2: review of diagnostic-log-write-curls-own-log-in-csharp: a separate reviewer run started
- 2026-12-11 23:46 lane-2: review of diagnostic-log-write-curls-own-log-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 23:46 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 23:46 lane-2: verify diagnostic-log-write-curls-own-log-in-csharp: exit 0: diagnostic-log-write-curls-own-log-in-csharp: verified
- 2026-12-11 23:46 lane-2: gates passed; done
