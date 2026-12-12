# Write the recipe code-generation-turn-a-command-into-csharp-in-csharp
key: write-code-generation-turn-a-command-into-csharp-in-csharp
kind: recipe
recipe: code-generation-turn-a-command-into-csharp-in-csharp
depends: [write-code-generation-turn-a-command-into-csharp]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `code-generation` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `code-generation-turn-a-command-into-csharp`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `code-generation-turn-a-command-into-csharp` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Turning a curl Command into C# or PowerShell in C#
Place: `Book/parts/04-advanced/chapters/07-porting-c-programs-with-libcurl/recipes/code-generation-turn-a-command-into-csharp-in-csharp/`
Task, from the reader's side: Your C# project starts from code curl generated with --csharp, and you want to run it against a Surl.Api server in a test to check it does what the command did.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold code-generation-turn-a-command-into-csharp-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `code-generation` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py code-generation-turn-a-command-into-csharp-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py code-generation-turn-a-command-into-csharp-in-csharp` and `build.py --only code-generation-turn-a-command-into-csharp-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:55 lane-1: started as author
- 2026-12-11 lane-1: done. Scaffolded and wrote the recipe (`program.cs`, `recipe.yml`, `recipe.adoc`). `lint.py` 0 findings; `verify.py` (source `.rel/p34/env.sh`): verified, 3 of 3 cases on Windows; `build.py --only` clean; plan row `drafted`. The programs did what the task needs: Curl.Api 0.4.0-preview.19 takes `csharp` in `ExtensionOptions`, and Surl.Api answers a POST with 401 as the console server does. Claims about PowerShell, `-f`, `-T`, cookies and Digest were left to the console twin (no case here). Defaults taken: none new. Inbox line written.
- 2026-12-11 16:58 lane-1: verify code-generation-turn-a-command-into-csharp-in-csharp: exit 0: code-generation-turn-a-command-into-csharp-in-csharp: verified
- 2026-12-11 16:58 lane-1: review of code-generation-turn-a-command-into-csharp-in-csharp: a separate reviewer run started
- 2026-12-11 16:59 lane-1: review of code-generation-turn-a-command-into-csharp-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 16:59 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 16:59 lane-1: verify code-generation-turn-a-command-into-csharp-in-csharp: exit 0: code-generation-turn-a-command-into-csharp-in-csharp: verified
- 2026-12-11 16:59 lane-1: failed: gate review_accepted: Book/parts/04-advanced/chapters/07-porting-c-programs-with-libcurl/recipes/code-generation-turn-a-command-into-csharp-in-csharp/review.md: verdict is 'send back', not accept. Findings: Checked against Book/REVIEW.md items 1 to 14, with recipe.yml, recipe.adoc, program.cs and verified.yml read, and `verify.py` re-run on the pinned programs (Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19): verified, all three cases pass.  1. Item 2 (Problem and title). The title says "C# or PowerShell", but the recipe covers `--csharp` only, as the Discussion admits. The Problem says the project "starts from code that `curl` generated with `--csharp`", yet the Solution never runs `curl`: it makes `Curl.Api` write the code. Satisfied by: a title that names C# only (a rename needs a decision record, ADR-0019, so the author decides) and a Problem in the reader's words, for example that they want a test that has `Curl.Api` write C# for a request and checks the code gets the same answer. 2. Item 7 (refusal). The POST case says the server wants a login and gives 401, but the Discussion names no `Surl.Api` option that loosens it, nor says why refusing is the default. Satisfied by: a case that starts the server with the option that accepts the POST (or an honest sentence that none is used here, with the reason), and a Discussion sentence resting on that case. I did not add the case. 3. Item 4.
- 2026-12-11 16:59 lane-2: started as author
- 2026-12-11 lane-2: applied the send-back findings. Problem rewritten in the reader's words (Curl.Api writes the C#, the test runs it); POST sentence now says honestly that no Surl.Api option is used and the 401 is what the server gives with no account and no uploads; the .NET 10 claim became a setup note and the work-folder sentence says only what the program does; a sentence says when the console twin is the right recipe. `lint.py` 0 findings, `verify.py` verified, `build.py --only` clean. Default taken: kept the title "Turning a curl Command into C# or PowerShell in C#" (a rename needs a decision record, ADR-0019); question in the inbox.
- 2026-12-11 17:01 lane-2: verify code-generation-turn-a-command-into-csharp-in-csharp: exit 0: code-generation-turn-a-command-into-csharp-in-csharp: verified
- 2026-12-11 17:01 lane-2: review of code-generation-turn-a-command-into-csharp-in-csharp: a separate reviewer run started
- 2026-12-11 17:03 lane-2: review of code-generation-turn-a-command-into-csharp-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-11 17:03 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:03 lane-2: verify code-generation-turn-a-command-into-csharp-in-csharp: exit 0: code-generation-turn-a-command-into-csharp-in-csharp: verified
- 2026-12-11 17:03 lane-2: gates passed; done
