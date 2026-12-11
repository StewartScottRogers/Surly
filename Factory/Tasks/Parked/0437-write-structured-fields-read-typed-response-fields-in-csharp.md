# Write the recipe structured-fields-read-typed-response-fields-in-csharp
key: write-structured-fields-read-typed-response-fields-in-csharp
kind: recipe
recipe: structured-fields-read-typed-response-fields-in-csharp
depends: [write-structured-fields-read-typed-response-fields]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `structured-fields` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `structured-fields-read-typed-response-fields`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `structured-fields-read-typed-response-fields` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading Structured Response Fields in C#
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/structured-fields-read-typed-response-fields-in-csharp/`
Task, from the reader's side: Your C# test reads a response's Cache-Status as typed values through Curl.Api instead of parsing the string.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold structured-fields-read-typed-response-fields-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `structured-fields` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py structured-fields-read-typed-response-fields-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py structured-fields-read-typed-response-fields-in-csharp` and `build.py --only structured-fields-read-typed-response-fields-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:52 lane-1: started as author
- 2026-12-11 lane-1 (author): parked, decision-pending. Found: the pinned Curl.Api (0.4.0-preview.17, `.rel/p33`) has no way to turn on `--structured-fields` and no way to return what it finds. The feature is a transfer hook (`StructuredFieldsExtension.HookFor`, `StructuredFieldsTransferHook`) activated by the `structured-fields` extension option value; `CurlClient.ApplyExtensionOptions` fills extension options from `CurlRequest.Dns` only; the hook's output goes to `-w` variables and `-v` info lines, which `CurlResponse` does not expose; `Curl.Api.xml` has no match for "structured"; the parser and value types are internal; Libcurl has no extension options. Parsing `CurlResponse.Headers` by hand is what the task rules out, so the recipe would be bent to fit; not written. Defaults taken (as 0427 to 0436): no recipe written, `plan.py scaffold` not run, plan row left `planned`, `verify.py`, `lint.py` and `build.py` not run by the lane (no recipe to run them on). Surl request item 3 now names this recipe too. Question and the Curl fault to file are in `Factory/Decisions-Inbox.md` under 0437. Acceptance box 4 met; the others wait on a Curl.Api release with the option.
- 2026-12-11 04:54 lane-1: verify structured-fields-read-typed-response-fields-in-csharp: exit 0: (no output)
- 2026-12-11 04:54 lane-1: failed: gate build_one: python3 Book/build/build.py --only structured-fields-read-typed-response-fields-in-csharp exited 1 --only: no recipe named structured-fields-read-typed-response-fields-in-csharp 
- 2026-12-11 05:35 planner: parked with the other C# twins: Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md).
