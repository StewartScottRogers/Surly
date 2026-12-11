# Write the recipe npipe-fetch-over-a-named-pipe-from-an-agent
key: write-npipe-fetch-over-a-named-pipe-from-an-agent
kind: recipe
recipe: npipe-fetch-over-a-named-pipe-from-an-agent
depends: [write-npipe-fetch-over-a-named-pipe]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `npipe` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `npipe-fetch-over-a-named-pipe`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `npipe-fetch-over-a-named-pipe` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching over a Windows Named Pipe from an Agent
Place: `Book/parts/01-foundations/chapters/09-choosing-where-surl-listens/recipes/npipe-fetch-over-a-named-pipe-from-an-agent/`
Task, from the reader's side: Your agent needs to query a local service that listens only on a Windows named pipe, through curl-mcp.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold npipe-fetch-over-a-named-pipe-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `npipe` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py npipe-fetch-over-a-named-pipe-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py npipe-fetch-over-a-named-pipe-from-an-agent` and `build.py --only npipe-fetch-over-a-named-pipe-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:34 lane-2: started as author
- 2026-12-11 lane-2 (author): PARKED, decision-pending. Found, against the pinned programs (`.rel/p33`, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): curl-mcp's `curl` tool refuses every `--npipe` value as `PathRefused`, "outside CURL_MCP_ROOT", because it checks the pipe name as a file path; a pipe never lies in the root. `CURL_MCP_ROOT=\\.\pipe\` makes the host fail with "An error occurred invoking 'curl'."; `transfer` has no pipe field. A bare name is refused by curl, exit 2, so only the root check blocks the feature. Probe: `plan.py scaffold` was run, then a C# MCP program (`start_server` on TCP plus an in-process `NamedPipeServerStream` relay, as the console twin's `pipe-relay.ps1`) and `verify.py --no-write` with 7 cases: solution, any-host, no-such-pipe, unix-socket, https all `PathRefused` (the program crashed on the null `standardOutput`); transfer `CurlExit 7`; bare-name `CurlExit 2` with curl's message. No honest recipe: the solution cannot run, and a workaround would bend it. Defaults taken: park (Defaults.md, "if nothing honest is possible"); scaffolded folder removed so no half-recipe breaks the book-wide lint; plan row set back from `drafted` to `planned`; this recipe added to Surl request row 8 (`Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, no pipe listener in surl-mcp); question and Curl fault in `Factory/Decisions-Inbox.md` under 0471. Lint, verify and build gates have no recipe to run.
- 2026-12-11 05:37 lane-2: verify npipe-fetch-over-a-named-pipe-from-an-agent: exit 0: (no output)
- 2026-12-11 05:37 lane-2: failed: gate build_one: python3 Book/build/build.py --only npipe-fetch-over-a-named-pipe-from-an-agent exited 1 --only: no recipe named npipe-fetch-over-a-named-pipe-from-an-agent 
- 2026-12-11 09:20 planner: moved to Parked (its status said parked; the runner had put it back in Backlog after one failure). Filed against Curl: Documentation/Bug-Reports/2026-12-11T0920-Curl-bug-report.md. Back to Backlog when a curl-mcp release passes --npipe through.
