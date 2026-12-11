# Write the recipe code-generation-turn-a-command-into-csharp
key: write-code-generation-turn-a-command-into-csharp
kind: recipe
recipe: code-generation-turn-a-command-into-csharp
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `code-generation` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `code-generation-turn-a-command-into-csharp`). The surface is the console (surl and curl).

Title: Turning a curl Command into C# or PowerShell
Place: `Book/parts/04-advanced/chapters/07-porting-c-programs-with-libcurl/recipes/code-generation-turn-a-command-into-csharp/`
Task, from the reader's side: You have a working curl command and want the same requests as C# HttpClient code with --csharp, or as a PowerShell script with --powershell.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold code-generation-turn-a-command-into-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `code-generation` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py code-generation-turn-a-command-into-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py code-generation-turn-a-command-into-csharp` and `build.py --only code-generation-turn-a-command-into-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:17 lane-1: started as author
- 2026-12-11 04:55 lane-1 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (schema 2, 24 cases) and `recipe.adoc`. Probed the pinned curl first: `--csharp`/`--powershell` write HttpClient C# and Invoke-RestMethod PowerShell as Curl ADR-1138 says; the generated files were run with `dotnet run` (.NET 11.0.101 SDK here) and `pwsh` against surl and fetch the same answers. `verify.py code-generation-turn-a-command-into-csharp` (source `.rel/p33/env.sh`, Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 24/24. `lint.py code-generation-turn-a-command-into-csharp`: clean except three forward references to the planned siblings `-in-csharp` and `-from-an-agent` (allowed). `build.py --only code-generation-turn-a-command-into-csharp`: rendered. Plan row status was already `drafted`. Defaults taken: tier, chapter and title as planned; `protocols: [code-generation]`; schema 2 for `timeout:`; second surl (`--user ann:secret`, own folder `locked`) to show how the generated Basic login is answered; references not archived (no `references/archive/` exists and no recipe archives yet; recorded key and address only). Found, not bent: `-f`, `-T`'s body, `-b`, and Digest login are not carried into the generated code; all match ADR-1138's "Left out", so they are claimed as behaviour, not filed. The Basic-for-Digest downgrade is in the inbox as a possible Curl fault for the planner. Surl needs no new server (nothing added to the Surl request). Bibliography gained `curl-adr-1138`, `dotnet-httpclient`, `pwsh-invoke-restmethod`. Proposed line in the inbox. Review lane still to run.
- 2026-12-11 04:22 lane-1: verify code-generation-turn-a-command-into-csharp: exit 0: code-generation-turn-a-command-into-csharp: verified
- 2026-12-11 04:22 lane-1: review of code-generation-turn-a-command-into-csharp: a separate reviewer run started
- 2026-12-11 04:24 lane-1: review of code-generation-turn-a-command-into-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 04:24 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 04:24 lane-1: verify code-generation-turn-a-command-into-csharp: exit 0: code-generation-turn-a-command-into-csharp: verified
- 2026-12-11 04:24 lane-1: gates passed; done
