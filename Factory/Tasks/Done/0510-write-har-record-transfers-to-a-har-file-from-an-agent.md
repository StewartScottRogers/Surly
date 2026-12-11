# Write the recipe har-record-transfers-to-a-har-file-from-an-agent
key: write-har-record-transfers-to-a-har-file-from-an-agent
kind: recipe
recipe: har-record-transfers-to-a-har-file-from-an-agent
depends: [write-har-record-transfers-to-a-har-file]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `har` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `har-record-transfers-to-a-har-file`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `har-record-transfers-to-a-har-file` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Recording Transfers to a HAR File from an Agent
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/har-record-transfers-to-a-har-file-from-an-agent/`
Task, from the reader's side: Your agent records the transfers it makes through curl-mcp to a HAR file for a person to inspect.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold har-record-transfers-to-a-har-file-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `har` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py har-record-transfers-to-a-har-file-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py har-record-transfers-to-a-har-file-from-an-agent` and `build.py --only har-record-transfers-to-a-har-file-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:50 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded; wrote recipe.yml, recipe.adoc and record-har.cs (scaffold program.cs removed). Probed curl-mcp first: --har works through the `curl` tool, the file is written even when curl exits 7, and a --har path outside CURL_MCP_ROOT is refused (PathRefused) before curl runs. Four cases: solution (one entry), several-in-one-call (order, reused connection connect -1, wait 700 ms to 4 s from surl --fault), refused-still-recorded (exit 7, status 0 entry), outside-the-root. verify.py against .rel/p33 (Windows): verified, 4 of 4 pass. lint.py: 0 blocking findings (one allowed forward reference to har-record-transfers-to-a-har-file-in-csharp). build.py --only: clean. Plan row already `drafted`. No Surl server missing, no Curl fault. Defaults taken: tier and chapter as the plan gives (advanced, 09-diagnosing-from-recorded-exchanges); HTTPS and -d request-body cases left to the console twin rather than repeated, which keeps the agent recipe to what differs (tool answer, confinement). Inbox line added for the author's accept.
- 2026-12-11 08:55 lane-1: verify har-record-transfers-to-a-har-file-from-an-agent: exit 0: har-record-transfers-to-a-har-file-from-an-agent: verified
- 2026-12-11 08:55 lane-1: review of har-record-transfers-to-a-har-file-from-an-agent: a separate reviewer run started
- 2026-12-11 08:56 lane-1: review of har-record-transfers-to-a-har-file-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:56 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:56 lane-1: verify har-record-transfers-to-a-har-file-from-an-agent: exit 0: har-record-transfers-to-a-har-file-from-an-agent: verified
- 2026-12-11 08:56 lane-1: gates passed; done
