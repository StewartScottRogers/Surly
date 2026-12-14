# Count an export when it arrives, not after the answer is written
key: revise-otel-count-an-export-when-it-arrives
kind: revision
recipe: otel-trace-transfers-with-opentelemetry-in-csharp
depends: []
status: done
## Why
The recipe is `broken` on Linux and flaky on Windows in CI run 49161926006. Its `StandInCollector.ServeAsync` keeps the export, writes its answer, and only then calls `arrived.Release()`. Curl v0.4.0-preview.22 closes the connection as soon as it has the status line, so writing the answer can throw `HttpListenerException`; the loop then ends without a word, and the program waits 10 seconds and throws "no span reached the collector", although the span is in `exports`. Curl's early close is reported in the newest `Documentation/Bug-Reports/*-Curl-bug-report.md`; the recipe must not depend on it being fixed.

To force the failure: put `await Task.Delay(50);` before `context.Response.Close();`. It then fails every time.
## Acceptance
- [x] The collector signals the arrival as soon as it has stored the export, before it answers
- [x] A client that closes early does not end the collector's loop, and no other exception is hidden
- [x] With the 50 ms delay put in temporarily, the `join` case passes 10 runs of 10; the delay is then taken out
- [x] Every case passes: `verify.py otel-trace-transfers-with-opentelemetry-in-csharp`; `lint.py` and `build.py --only` are clean
- [x] The program stays readable (the human-readable-csharp rules) and no claim changes
- [x] The console and agent twins' stand-in collectors are checked for the same fault, and the result is in the Log
## Log
- 2026-12-13 planner (interactive): cause found and proved while tracking down the CI failure.
- 2026-12-13 15:32 lane-1: started as author
- 2026-12-13 lane-1 (author): `StandInCollector.ServeAsync` now releases `arrived` as soon as the export is stored, then answers in a new `AnswerAsync`, which catches only `HttpListenerException` and `ObjectDisposedException` (client hung up, or listener stopped mid-answer) and aborts the response. No claim or prose changed. Proof: with a 50 ms delay before `context.Response.Close()`, `join` passed 10/10 on Windows and 10/10 on Linux (`mcr.microsoft.com/dotnet/sdk:11.0` container, packages from nuget.org); the delay is out. A probe showed a failed write is `HttpListenerException` on Linux as on Windows. `verify.py` verified all five cases (Windows), `lint.py` 0 findings, `build.py --only` clean. Twins: neither has this fault, because neither waits on anything that happens after the answer is written. The console twin's collector is `surl -v`, read from its log by a later case; the agent twin's is `surl-mcp`, whose `ReadReceivedTextsAsync` polls `get_exchanges` for up to 5 s and then reads what was received anyway. Neither was re-run or changed. Default taken: none.
- 2026-12-13 15:50 lane-1: verify otel-trace-transfers-with-opentelemetry-in-csharp: exit 0: otel-trace-transfers-with-opentelemetry-in-csharp: verified
- 2026-12-13 15:50 lane-1: review of otel-trace-transfers-with-opentelemetry-in-csharp: a separate reviewer run started
- 2026-12-13 15:52 lane-1: review of otel-trace-transfers-with-opentelemetry-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-13 15:52 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-13 15:53 lane-1: verify otel-trace-transfers-with-opentelemetry-in-csharp: exit 0: otel-trace-transfers-with-opentelemetry-in-csharp: verified
- 2026-12-13 15:53 lane-1: gates passed; done
