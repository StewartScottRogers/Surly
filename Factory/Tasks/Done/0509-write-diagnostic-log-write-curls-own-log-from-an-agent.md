# Write the recipe diagnostic-log-write-curls-own-log-from-an-agent
key: write-diagnostic-log-write-curls-own-log-from-an-agent
kind: recipe
recipe: diagnostic-log-write-curls-own-log-from-an-agent
depends: [write-diagnostic-log-write-curls-own-log]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `diagnostic-log` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `diagnostic-log-write-curls-own-log`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `diagnostic-log-write-curls-own-log` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Writing Curl's Own Diagnostic Log from an Agent
Place: `Book/parts/01-foundations/chapters/08-finding-out-why-a-fetch-failed/recipes/diagnostic-log-write-curls-own-log-from-an-agent/`
Task, from the reader's side: Your agent turns on curl's diagnostic log through curl-mcp and reads it to find why a fetch failed.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold diagnostic-log-write-curls-own-log-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `diagnostic-log` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py diagnostic-log-write-curls-own-log-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py diagnostic-log-write-curls-own-log-from-an-agent` and `build.py --only diagnostic-log-write-curls-own-log-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:50 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (9 cases), `recipe.adoc` and the agent program `diagnostic-log.cs` (template `program.cs` replaced). `protocols: [diagnostic-log]`; the steps call curl-mcp's `curl` tool with `--log-level` and `--log-file` for real (curl-mcp classifies `--log-file` as a path confined to `CURL_MCP_ROOT`, `--log-level` as allowed). `verify.py diagnostic-log-write-curls-own-log-from-an-agent` with `.rel/p33/env.sh` on Windows: **verified**, 9 of 9. `lint.py`: 1 finding, the allowed forward reference to the planned `diagnostic-log-write-curls-own-log-in-csharp`. `build.py --only`: clean. Plan row already `drafted`. surl-mcp serves what is needed (a file and a 404, `stop_server` for a refusal): no Surl request row. No Curl fault. Found while writing: verify runs every case in one folder, so the program deletes the log before each run (a stale `curl.log` otherwise read as this run's). Defaults taken: references `curl-readme` and `surl-readme` (no bibliography key for curl-mcp's README; the confinement rule is cited to `curl-readme`); log lines printed as level and part, with the message only of warnings, errors and replies cut at the first parenthesis and the port shown as PORT, because the time stamps, ports, timings and Windows refusal text vary; the line-shape and unopenable-file cases left to the console twin. Inbox line added. C# checked against the human-readable-csharp skill.
- 2026-12-11 08:55 lane-1: verify diagnostic-log-write-curls-own-log-from-an-agent: exit 0: diagnostic-log-write-curls-own-log-from-an-agent: verified
- 2026-12-11 08:55 lane-1: review of diagnostic-log-write-curls-own-log-from-an-agent: a separate reviewer run started
- 2026-12-11 08:57 lane-1: review of diagnostic-log-write-curls-own-log-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 08:57 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:57 lane-1: verify diagnostic-log-write-curls-own-log-from-an-agent: exit 0: diagnostic-log-write-curls-own-log-from-an-agent: verified
- 2026-12-11 08:57 lane-1: gates passed; done
