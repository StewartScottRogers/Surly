# Write the recipe segments-download-a-file-in-parallel-ranges-from-an-agent
key: write-segments-download-a-file-in-parallel-ranges-from-an-agent
kind: recipe
recipe: segments-download-a-file-in-parallel-ranges-from-an-agent
depends: [write-segments-download-a-file-in-parallel-ranges]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `segments` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `segments-download-a-file-in-parallel-ranges`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `segments-download-a-file-in-parallel-ranges` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Downloading One Large File in Parallel Ranges from an Agent
Place: `Book/parts/01-foundations/chapters/06-fetching-part-of-a-file/recipes/segments-download-a-file-in-parallel-ranges-from-an-agent/`
Task, from the reader's side: Your agent fetches a large file through curl-mcp in parallel segments and checks its size and digest.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold segments-download-a-file-in-parallel-ranges-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `segments` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py segments-download-a-file-in-parallel-ranges-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py segments-download-a-file-in-parallel-ranges-from-an-agent` and `build.py --only segments-download-a-file-in-parallel-ranges-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 07:46 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded; wrote `segments.cs` (C# on ModelContextProtocol.Core 2.4.0), `recipe.yml` (4 cases: solution, one-segment, too-many, missing-file) and `recipe.adoc`; removed the template's `program.cs`. curl-mcp's `transfer` has no segments field (tool schema checked), so the agent uses the `curl` tool with `--segments`, `-s`, `-S`, `-o`, `-w`, `-f`. Found: curl sends a `Range: bytes=0-0` probe before the segments, and sometimes carries two segments over one connection (3 or 4 connections seen for 4 segments); with 400,000 bytes a reused connection's second request head fell past `get_exchanges`' 64 KiB cut, so the file is 40,000 bytes and no connection count is claimed. `verify.py segments-download-a-file-in-parallel-ranges-from-an-agent` (source `.rel/p33/env.sh`, Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 4 of 4 pass. `lint.py <key>`: exit 0, one allowed forward reference (`segments-download-a-file-in-parallel-ranges-in-csharp`, planned). `build.py --only <key>`: clean. Plan row status `drafted`. Defaults taken: tier and chapter as planned (foundations/06-fetching-part-of-a-file); file size 40,000 bytes (above); `-S` added so the refusal message reaches `standardError`. No Curl fault; no Surl request row (surl serves this fully). Inbox line added for the author's accept. Review lane still to run.
- 2026-12-11 07:50 lane-2: verify segments-download-a-file-in-parallel-ranges-from-an-agent: exit 0: segments-download-a-file-in-parallel-ranges-from-an-agent: verified
- 2026-12-11 07:50 lane-2: review of segments-download-a-file-in-parallel-ranges-from-an-agent: a separate reviewer run started
- 2026-12-11 07:51 lane-2: review of segments-download-a-file-in-parallel-ranges-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 07:51 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 07:51 lane-2: verify segments-download-a-file-in-parallel-ranges-from-an-agent: exit 0: segments-download-a-file-in-parallel-ranges-from-an-agent: verified
- 2026-12-11 07:52 lane-2: gates passed; done
