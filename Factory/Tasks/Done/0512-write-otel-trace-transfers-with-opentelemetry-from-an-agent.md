# Write the recipe otel-trace-transfers-with-opentelemetry-from-an-agent
key: write-otel-trace-transfers-with-opentelemetry-from-an-agent
kind: recipe
recipe: otel-trace-transfers-with-opentelemetry-from-an-agent
depends: [write-otel-trace-transfers-with-opentelemetry]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `otel` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `otel-trace-transfers-with-opentelemetry`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `otel-trace-transfers-with-opentelemetry` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Tracing Transfers with OpenTelemetry from an Agent
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/otel-trace-transfers-with-opentelemetry-from-an-agent/`
Task, from the reader's side: Your agent's calls through curl-mcp join a trace, so a person can follow them in the tracing back end.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold otel-trace-transfers-with-opentelemetry-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `otel` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py otel-trace-transfers-with-opentelemetry-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py otel-trace-transfers-with-opentelemetry-from-an-agent` and `build.py --only otel-trace-transfers-with-opentelemetry-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:56 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded; wrote `recipe.yml` (schema 2, surface mcp, 4 cases), `recipe.adoc` and `trace-transfers.cs` (MCP SDK 2.4.0). Found: curl-mcp's `curl` tool passes `--otel-endpoint` through; surl-mcp's `get_exchanges` records the traceparent the server got and the whole export POST at the stand-in collector, which answers 401 (no server of Surl's accepts an OTLP export). Without `-s` the progress meter is interleaved with the warning in `standardError`, so the warning case uses `--no-progress-meter`. verify.py against `.rel/p33` (source env.sh, hosts on PATH): verified, 4 of 4 pass (windows). lint.py: 0 findings. build.py --only: rendered. Plan row already `drafted`. Surl request 2026-12-10T2320 item 2: this recipe added to the otel entry. No Curl fault. Defaults taken: tier and chapter as planned; console-only cases (404, -f, --log-file, invalid traceparent, two URLs, collector down, non-URL endpoint, --extended-help) left to the console twin; console twin's See Also not edited (Lanes.md: author lane must not change another recipe), so the link is one way; asked the planner in the inbox for a revision task. Inbox line written.
- 2026-12-11 09:00 lane-2: verify otel-trace-transfers-with-opentelemetry-from-an-agent: exit 0: otel-trace-transfers-with-opentelemetry-from-an-agent: verified
- 2026-12-11 09:00 lane-2: review of otel-trace-transfers-with-opentelemetry-from-an-agent: a separate reviewer run started
- 2026-12-11 09:02 lane-2: review of otel-trace-transfers-with-opentelemetry-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 09:02 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 09:02 lane-2: verify otel-trace-transfers-with-opentelemetry-from-an-agent: exit 0: otel-trace-transfers-with-opentelemetry-from-an-agent: verified
- 2026-12-11 09:02 lane-2: gates passed; done
