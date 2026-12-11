# Write the recipe plugin-protocol-teach-curl-a-new-scheme-from-an-agent
key: write-plugin-protocol-teach-curl-a-new-scheme-from-an-agent
kind: recipe
recipe: plugin-protocol-teach-curl-a-new-scheme-from-an-agent
depends: [write-plugin-protocol-teach-curl-a-new-scheme]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `plugin-protocol` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `plugin-protocol-teach-curl-a-new-scheme`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `plugin-protocol-teach-curl-a-new-scheme` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Teaching curl a New URL Scheme with a Helper Program from an Agent
Place: `Book/parts/04-advanced/chapters/06-hooks-and-custom-servers/recipes/plugin-protocol-teach-curl-a-new-scheme-from-an-agent/`
Task, from the reader's side: Your agent fetches URLs of an in-house scheme through curl-mcp, served by a curl-proto- helper program.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold plugin-protocol-teach-curl-a-new-scheme-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `plugin-protocol` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py plugin-protocol-teach-curl-a-new-scheme-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py plugin-protocol-teach-curl-a-new-scheme-from-an-agent` and `build.py --only plugin-protocol-teach-curl-a-new-scheme-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:58 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (schema 2, 11 cases), `vault-agent.cs` (MCP SDK 2.4.0, the scaffold's `program.cs` renamed for what it does) and `recipe.adoc`. Helper and vault match the console twin: `curl-proto-vault` (sh) and its `.cmd` shim as fixtures; surl-mcp `start_server` with `--allow-uploads --allow-anonymous` and the file in memory, in place of the twin's `--directory vault`; uploads checked with `read_file`. The helper reaches curl through curl-mcp's own `PATH`, given in the host's environment. `verify.py plugin-protocol-teach-curl-a-new-scheme-from-an-agent` (source `.rel/p33/env.sh`, Windows): **verified**, 11 of 11 (surl-mcp 0.1.18, curl-mcp 0.4.0-preview.17). Earlier runs: broken on `read_file` (my program read `StructuredContent`, which surl-mcp's `read_file` leaves empty; then `JsonSerializer` is off in a file-based app) and on `extensions-off`. `lint.py <key>` exit 0, one allowed forward reference (`plugin-protocol-teach-curl-a-new-scheme-in-csharp`, planned); `build.py --only <key>` clean. Plan row status `drafted` (already set). Curl fault found: `CURL_EXTENSIONS=0` in curl-mcp's environment does not stop the `curl` tool running a `curl-proto-` helper, though `transfer` and `version` obey it (ADR-1071, Plugin:ADR1142-Reserved-4); written in the inbox for the planner to file. Defaults taken: (1) "a failing case: program or book" → the program, since Curl's ADR-1071 agrees with the claim; the recipe is not bent to the fault: its `extensions-off` case uses `transfer`, and the prose says nothing about the `curl` tool under `CURL_EXTENSIONS=0`; (2) Windows prints the helper as `curl-proto-vault.cmd`; the program drops `.cmd` so all platforms print one line, said in the prose. No Surl row added: surl-mcp served everything. The twin already links here from See Also. Inbox line written for the author's accept.
- 2026-12-11 09:05 lane-2: verify plugin-protocol-teach-curl-a-new-scheme-from-an-agent: exit 0: plugin-protocol-teach-curl-a-new-scheme-from-an-agent: verified
- 2026-12-11 09:05 lane-2: review of plugin-protocol-teach-curl-a-new-scheme-from-an-agent: a separate reviewer run started
- 2026-12-11 09:07 lane-2: review of plugin-protocol-teach-curl-a-new-scheme-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 09:07 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 09:07 lane-2: verify plugin-protocol-teach-curl-a-new-scheme-from-an-agent: exit 0: plugin-protocol-teach-curl-a-new-scheme-from-an-agent: verified
- 2026-12-11 09:07 lane-2: gates passed; done
