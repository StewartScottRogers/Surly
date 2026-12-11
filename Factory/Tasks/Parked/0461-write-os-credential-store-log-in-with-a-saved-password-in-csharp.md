# Write the recipe os-credential-store-log-in-with-a-saved-password-in-csharp
key: write-os-credential-store-log-in-with-a-saved-password-in-csharp
kind: recipe
recipe: os-credential-store-log-in-with-a-saved-password-in-csharp
depends: [write-os-credential-store-log-in-with-a-saved-password]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `os-credential-store` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `os-credential-store-log-in-with-a-saved-password`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `os-credential-store-log-in-with-a-saved-password` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Logging In with a Password from the System Credential Store in C#
Place: `Book/parts/03-secure-servers/chapters/01-requiring-a-login/recipes/os-credential-store-log-in-with-a-saved-password-in-csharp/`
Task, from the reader's side: Your C# tool logs in to a Surl.Api server through Curl.Api with a password kept in the platform's credential store, never in code.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold os-credential-store-log-in-with-a-saved-password-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `os-credential-store` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py os-credential-store-log-in-with-a-saved-password-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py os-credential-store-log-in-with-a-saved-password-in-csharp` and `build.py --only os-credential-store-log-in-with-a-saved-password-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
