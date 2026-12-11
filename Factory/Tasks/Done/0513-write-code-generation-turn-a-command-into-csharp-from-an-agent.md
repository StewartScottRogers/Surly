# Write the recipe code-generation-turn-a-command-into-csharp-from-an-agent
key: write-code-generation-turn-a-command-into-csharp-from-an-agent
kind: recipe
recipe: code-generation-turn-a-command-into-csharp-from-an-agent
depends: [write-code-generation-turn-a-command-into-csharp]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `code-generation` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `code-generation-turn-a-command-into-csharp`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `code-generation-turn-a-command-into-csharp` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Turning a curl Command into C# or PowerShell from an Agent
Place: `Book/parts/04-advanced/chapters/07-porting-c-programs-with-libcurl/recipes/code-generation-turn-a-command-into-csharp-from-an-agent/`
Task, from the reader's side: Your agent turns a curl command it worked out into C# or PowerShell through curl-mcp, for a person to keep.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold code-generation-turn-a-command-into-csharp-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `code-generation` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py code-generation-turn-a-command-into-csharp-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py code-generation-turn-a-command-into-csharp-from-an-agent` and `build.py --only code-generation-turn-a-command-into-csharp-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:57 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded and written. `code-generation.cs` (MCP SDK 2.4.0) drives surl-mcp `start_server`/`stop_server` and curl-mcp's `curl` tool with `--csharp`/`--powershell` (plus `-s`, `-H`, `-d`, `-u`, `--digest`, `--extended-help`), reading the generated files back. `verify.py code-generation-turn-a-command-into-csharp-from-an-agent` with `.rel/p33/env.sh`: verified, 8 of 8 cases pass (Windows, surl-mcp 0.1.18, curl-mcp 0.4.0-preview.17). `lint.py` exit 0, one allowed forward reference (`code-generation-turn-a-command-into-csharp-in-csharp`, planned); `build.py --only` clean; plan row status `drafted`. Found: `--csharp nosuch/get.cs` writes nothing yet exits 0 with only a warning in standardError; upstream `--libcurl` behaves the same, so recorded in the recipe as a claim, not filed as a Curl fault. surl serves this fully: no Surl request row. Defaults taken: tier and chapter as planned; running the generated code and the `-L`/`--compressed`/several-URL, `-f`, `-T`, `-b` cases left to the console twin, whose cases prove them; the login case reads login.ps1 only, as the console twin does. Inbox line added for the author's accept.
- 2026-12-11 09:02 lane-2: verify code-generation-turn-a-command-into-csharp-from-an-agent: exit 0: code-generation-turn-a-command-into-csharp-from-an-agent: verified
- 2026-12-11 09:02 lane-2: review of code-generation-turn-a-command-into-csharp-from-an-agent: a separate reviewer run started
- 2026-12-11 09:04 lane-2: review of code-generation-turn-a-command-into-csharp-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 09:04 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 09:04 lane-2: verify code-generation-turn-a-command-into-csharp-from-an-agent: exit 0: code-generation-turn-a-command-into-csharp-from-an-agent: verified
- 2026-12-11 09:04 lane-2: gates passed; done
