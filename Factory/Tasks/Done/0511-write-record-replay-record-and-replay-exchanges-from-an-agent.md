# Write the recipe record-replay-record-and-replay-exchanges-from-an-agent
key: write-record-replay-record-and-replay-exchanges-from-an-agent
kind: recipe
recipe: record-replay-record-and-replay-exchanges-from-an-agent
depends: [write-record-replay-record-and-replay-exchanges]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `record-replay` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `record-replay-record-and-replay-exchanges`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `record-replay-record-and-replay-exchanges` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Recording Exchanges and Replaying Them Offline from an Agent
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/record-replay-record-and-replay-exchanges-from-an-agent/`
Task, from the reader's side: Your agent records exchanges through curl-mcp and replays them later to repeat a run offline.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold record-replay-record-and-replay-exchanges-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `record-replay` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py record-replay-record-and-replay-exchanges-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py record-replay-record-and-replay-exchanges-from-an-agent` and `build.py --only record-replay-record-and-replay-exchanges-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:51 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (6 cases, `protocols: [record-replay]`, `mcp-tools: [start_server, stop_server, curl]`), `program.cs` (C# on ModelContextProtocol.Core 2.4.0, starts surl-mcp and curl-mcp; passes `--record`, `--replay` and `--connect-to` through curl-mcp's `curl` tool) and `recipe.adoc`. `verify.py record-replay-record-and-replay-exchanges-from-an-agent` against `.rel/p33` (source env.sh), Windows: **verified**, 6 of 6. `lint.py` 0 findings; `build.py --only` clean. Plan row already `drafted`. Found: the failure `text` carries curl's message only with `-S` (with `-s` alone it is `curl exit code N (Name)`); `--record` outside `CURL_MCP_ROOT` is `PathRefused` before curl runs (ADR-1310, added to the bibliography as `curl-adr-1310`). The programs do what the task needs: no Curl fault, no Surl request row (surl serves files; record-replay is curl's alone). Defaults taken: tier and chapter as planned; record-format, `-i`, headers/method-in-key, recorded-404 and `--extended-help` cases left to the console twin, whose cases prove them; console twin's See Also already links here. Inbox line added for the author's accept.
- 2026-12-11 08:56 lane-1: verify record-replay-record-and-replay-exchanges-from-an-agent: exit 0: record-replay-record-and-replay-exchanges-from-an-agent: verified
- 2026-12-11 08:56 lane-1: review of record-replay-record-and-replay-exchanges-from-an-agent: a separate reviewer run started
- 2026-12-11 08:58 lane-1: review of record-replay-record-and-replay-exchanges-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 08:58 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:58 lane-1: verify record-replay-record-and-replay-exchanges-from-an-agent: exit 0: record-replay-record-and-replay-exchanges-from-an-agent: verified
- 2026-12-11 08:58 lane-1: gates passed; done
