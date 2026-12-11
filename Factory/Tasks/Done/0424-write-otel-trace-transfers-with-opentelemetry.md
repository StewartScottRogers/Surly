# Write the recipe otel-trace-transfers-with-opentelemetry
key: write-otel-trace-transfers-with-opentelemetry
kind: recipe
recipe: otel-trace-transfers-with-opentelemetry
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `otel` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `otel-trace-transfers-with-opentelemetry`). The surface is the console (surl and curl).

Title: Tracing Transfers with OpenTelemetry
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/otel-trace-transfers-with-opentelemetry/`
Task, from the reader's side: Your services are traced with OpenTelemetry, and you want curl's requests to carry a traceparent and export their spans to an OTLP/HTTP collector with --otel-endpoint.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold otel-trace-transfers-with-opentelemetry` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `otel` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py otel-trace-transfers-with-opentelemetry` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py otel-trace-transfers-with-opentelemetry` and `build.py --only otel-trace-transfers-with-opentelemetry` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:09 lane-2: started as author
- 2026-12-11 04:40 lane-2 (author): wrote `otel-trace-transfers-with-opentelemetry` (recipe.yml, 24 cases; recipe.adoc) in the scaffolded folder; plan row already `drafted`. `verify.py otel-trace-transfers-with-opentelemetry` with `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 24 of 24. `lint.py otel-trace-transfers-with-opentelemetry`: 0 findings. `build.py --only otel-trace-transfers-with-opentelemetry`: rendered.
  Found: surl has no OTLP collector and cannot answer a POST with 2xx (401 anonymous; 405 with `--allow-anonymous`; `--fault error` refuses `reply=200 OK`). Default taken (A claim with no source → a case instead): a second `surl -v --log-file collector.log` stands in; its log holds the export POST whole, so every span claim is read from it with a file:// URL; the recipe says surl refuses the span and claims nothing about a successful export. Added the recipe to item 2 (an answer of the test's own to a POST) of the Surl request `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, 2026-12-11.
  Curl fault found (inbox, for the planner to file): a `file://` transfer exports a span (`url.full` the file URL, `server.address` "", `server.port` -1), against Curl ADR-1134 "not HTTP is left alone" and `--extended-help` "Traces HTTP transfers". Not claimed by the recipe.
  Proposed line written in `Factory/Decisions-Inbox.md` for the author's accept (batch-18 is reviewed by sample at batch end, per the author's answer of 2026-12-10). Probe servers I started were stopped by PID only.
- 2026-12-11 04:15 lane-2: verify otel-trace-transfers-with-opentelemetry: exit 0: otel-trace-transfers-with-opentelemetry: verified
- 2026-12-11 04:15 lane-2: review of otel-trace-transfers-with-opentelemetry: a separate reviewer run started
- 2026-12-11 04:17 lane-2: review of otel-trace-transfers-with-opentelemetry: the reviewer run ended after 2 min, exit 0
- 2026-12-11 04:17 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 04:17 lane-2: verify otel-trace-transfers-with-opentelemetry: exit 0: otel-trace-transfers-with-opentelemetry: verified
- 2026-12-11 04:17 lane-2: gates passed; done
