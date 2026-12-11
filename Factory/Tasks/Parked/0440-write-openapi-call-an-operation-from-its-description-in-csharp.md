# Write the recipe openapi-call-an-operation-from-its-description-in-csharp
key: write-openapi-call-an-operation-from-its-description-in-csharp
kind: recipe
recipe: openapi-call-an-operation-from-its-description-in-csharp
depends: [write-openapi-call-an-operation-from-its-description]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `openapi` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `openapi-call-an-operation-from-its-description`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `openapi-call-an-operation-from-its-description` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling an API Operation from Its OpenAPI Description in C#
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/openapi-call-an-operation-from-its-description-in-csharp/`
Task, from the reader's side: Your C# contract test builds each request from the API's OpenAPI description through Curl.Api and sends it to a stand-in server.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold openapi-call-an-operation-from-its-description-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `openapi` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py openapi-call-an-operation-from-its-description-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py openapi-call-an-operation-from-its-description-in-csharp` and `build.py --only openapi-call-an-operation-from-its-description-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:58 lane-2: started as author
- 2026-12-11 lane-2 (author): parked, decision-pending. The pinned Curl.Api (0.4.0-preview.17, Curl 3e981616e1, `.rel/p33`) cannot build a request from an OpenAPI description. `--openapi`/`--operation`/`--openapi-server` are a command-line argument expander, `Curl.Extension.OpenApi.OpenApiArgumentExpander`, run only by the console `curl` (`CurlCommandRunner.CommandLineParsing.cs`), which rewrites the description into further `curl` arguments. `Curl.Api.xml` has 0 matches for "openapi"; `CurlRequest` has no such member; Curl.Api takes no command-line arguments. The expander class is public in the package but returns argument strings, and the parser, serializer and request builder are internal; mapping its `-X`/`-H`/`-b`/body arguments into a `CurlRequest` by hand would be the test's code, not the feature, so ADR-0023 item 4 and the task cannot be met and such a recipe would be bent to fit. Surl does not block (console twin uses `surl --directory` and an echo stand-in; Surl request items 2 and 3 already name OpenAPI), so no row added. Default taken (as 0427 to 0439): no recipe written, nothing scaffolded, plan row left `planned`; verify, lint and build have no recipe to run (a `build.py --only` "no recipe named" failure is expected). Question and a Curl fault for the planner appended to `Factory/Decisions-Inbox.md`. Acceptance box met: the fourth.
- 2026-12-11 04:59 lane-2: verify openapi-call-an-operation-from-its-description-in-csharp: exit 0: (no output)
- 2026-12-11 04:59 lane-2: failed: gate build_one: python3 Book/build/build.py --only openapi-call-an-operation-from-its-description-in-csharp exited 1 --only: no recipe named openapi-call-an-operation-from-its-description-in-csharp 
- 2026-12-11 04:59 lane-1: started as author
- 2026-12-11 lane-1 (author): retry after the build_one gate failure. Re-checked: `.rel/p33/nuget/surly.curl.api/0.4.0-preview.17/lib/net10.0/Curl.Api.xml` still has 0 matches for "openapi", so lane-2's finding stands. Default taken (same as lane-2, as 0427 to 0439): stay parked, decision-pending; no recipe written or scaffolded, plan row left `planned`. The inbox already holds the question and the Curl fault (Decisions-Inbox.md line 181), so nothing added there. The build_one gate cannot pass without a recipe; the runner should park this task (decision-pending), not retry it. Acceptance box met: the fourth only.
- 2026-12-11 04:59 lane-1: verify openapi-call-an-operation-from-its-description-in-csharp: exit 0: (no output)
- 2026-12-11 04:59 lane-1: failed: gate build_one: python3 Book/build/build.py --only openapi-call-an-operation-from-its-description-in-csharp exited 1 --only: no recipe named openapi-call-an-operation-from-its-description-in-csharp 
- 2026-12-11 04:59 lane-1: parked after 2 failed tries; the next lane takes the next ready task
