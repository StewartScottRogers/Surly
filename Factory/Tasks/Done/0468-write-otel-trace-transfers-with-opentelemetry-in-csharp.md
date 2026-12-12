# Write the recipe otel-trace-transfers-with-opentelemetry-in-csharp
key: write-otel-trace-transfers-with-opentelemetry-in-csharp
kind: recipe
recipe: otel-trace-transfers-with-opentelemetry-in-csharp
depends: [write-otel-trace-transfers-with-opentelemetry]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `otel` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `otel-trace-transfers-with-opentelemetry`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `otel-trace-transfers-with-opentelemetry` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Tracing Transfers with OpenTelemetry in C#
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/otel-trace-transfers-with-opentelemetry-in-csharp/`
Task, from the reader's side: Your C# test checks each request through Curl.Api carries a traceparent and that its span reaches a stand-in OTLP collector.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold otel-trace-transfers-with-opentelemetry-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `otel` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py otel-trace-transfers-with-opentelemetry-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py otel-trace-transfers-with-opentelemetry-in-csharp` and `build.py --only otel-trace-transfers-with-opentelemetry-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:54 lane-2: started as author
- 2026-12-11 lane-2 author: scaffolded and wrote `otel-trace-transfers-with-opentelemetry-in-csharp`. Surl has no OTLP collector, so `program.cs` hosts its own `HttpListener` collector (answers 200) and uses `SurlServer` with `RecordExchanges` as the file server; the recipe says so. Five cases (traced, join, not-found, refused, untraced). `lint.py` 0 findings; `verify.py` run against `.rel/p34`: verified (Windows); `build.py --only` clean; plan row `drafted`. Added row 23 for this recipe to `Documentation/Bug-Reports/2026-12-11T1520-Surl-bug-report.md`. No Curl fault found. Defaults taken: none new. Not done (author may not touch other recipes): the console twin's See Also does not link here; inbox line asks for a revision.
- 2026-12-11 16:58 lane-2: verify otel-trace-transfers-with-opentelemetry-in-csharp: exit 0: otel-trace-transfers-with-opentelemetry-in-csharp: verified
- 2026-12-11 16:58 lane-2: review of otel-trace-transfers-with-opentelemetry-in-csharp: a separate reviewer run started
- 2026-12-11 16:59 lane-2: review of otel-trace-transfers-with-opentelemetry-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 16:59 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 16:59 lane-2: verify otel-trace-transfers-with-opentelemetry-in-csharp: exit 0: otel-trace-transfers-with-opentelemetry-in-csharp: verified
- 2026-12-11 16:59 lane-2: gates passed; done
