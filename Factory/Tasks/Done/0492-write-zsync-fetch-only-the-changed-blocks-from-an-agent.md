# Write the recipe zsync-fetch-only-the-changed-blocks-from-an-agent
key: write-zsync-fetch-only-the-changed-blocks-from-an-agent
kind: recipe
recipe: zsync-fetch-only-the-changed-blocks-from-an-agent
depends: [write-zsync-fetch-only-the-changed-blocks]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `zsync` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `zsync-fetch-only-the-changed-blocks`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `zsync-fetch-only-the-changed-blocks` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching Only the Changed Blocks of a File from an Agent
Place: `Book/parts/01-foundations/chapters/06-fetching-part-of-a-file/recipes/zsync-fetch-only-the-changed-blocks-from-an-agent/`
Task, from the reader's side: Your agent updates a large local file to a new version through curl-mcp by zsync, downloading only what changed.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold zsync-fetch-only-the-changed-blocks-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `zsync` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py zsync-fetch-only-the-changed-blocks-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py zsync-fetch-only-the-changed-blocks-from-an-agent` and `build.py --only zsync-fetch-only-the-changed-blocks-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 07:52 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded; wrote `recipe.yml` (4 cases), `recipe.adoc`, `zsync.cs` (C# on ModelContextProtocol.Core 2.4.0: surl-mcp `start_server`/`get_exchanges`, curl-mcp `curl` tool with `--zsync`, `--zsync-seed`, `-s -S -o -w`) and `mcp.json`. `verify.py zsync-fetch-only-the-changed-blocks-from-an-agent` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17), Windows: **verified**, 4 of 4. `lint.py`: exit 0, one allowed forward reference (`-in-csharp` twin, planned). `build.py --only`: clean. Plan row status `drafted`. Found: with a seed holding every block curl never requests the file (status 000), yet `%{size_download}` reports 64, the bytes written; the prose says to read `get_exchanges` for what crossed the network. No Curl fault, no Surl gap (no request row needed). Default taken: the agent fetches the control file from the server with an ordinary download instead of a fixture (most reasonable reading of an agent's task); the console twin's control-file bytes are reused as constants, no MD4 in the program. Inbox line added.
- 2026-12-11 07:54 lane-1: verify zsync-fetch-only-the-changed-blocks-from-an-agent: exit 0: zsync-fetch-only-the-changed-blocks-from-an-agent: verified
- 2026-12-11 07:54 lane-1: review of zsync-fetch-only-the-changed-blocks-from-an-agent: a separate reviewer run started
- 2026-12-11 07:56 lane-1: review of zsync-fetch-only-the-changed-blocks-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 07:56 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 07:56 lane-1: verify zsync-fetch-only-the-changed-blocks-from-an-agent: exit 0: zsync-fetch-only-the-changed-blocks-from-an-agent: verified
- 2026-12-11 07:56 lane-1: gates passed; done
