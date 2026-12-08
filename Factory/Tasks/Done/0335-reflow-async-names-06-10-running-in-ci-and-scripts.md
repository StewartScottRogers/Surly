# Name the Task-returning local functions of part 6, running in ci and scripts, with the Async suffix (14 recipes)
key: reflow-async-names-06-10-running-in-ci-and-scripts
kind: reflow
recipes: [curl-build-test-urls-safely, curl-check-what-a-build-supports, surl-keep-the-server-log-for-a-failed-run-from-an-agent, surl-keep-the-server-log-for-a-failed-run-in-csharp, surl-repeat-a-failure-with-a-fixed-seed-from-an-agent, surl-repeat-a-failure-with-a-fixed-seed-in-csharp, surl-run-a-test-server-in-ci-from-an-agent, surl-run-a-test-server-in-ci-in-csharp, surl-run-tests-in-parallel-without-clashes-from-an-agent, surl-run-tests-in-parallel-without-clashes-in-csharp, surl-send-server-logs-to-test-output, surl-smoke-test-every-listener-from-an-agent, surl-smoke-test-every-listener-in-csharp, surl-stop-servers-cleanly-in-teardown]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/10-running-in-ci-and-scripts`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 02:09 lane-1: started as author
- 2026-12-08 lane-1: done. 57 Task-returning local functions and methods renamed with the Async suffix across the 14 programs (193 lines, identifiers only), every call site and method-group use renamed with them. Left alone on purpose: the record property `WorkerResult.Worker`, the `// Run:` comment, tuple fields, `TcpListener.Start()`, `HttpMethod.Get` and every Surl, Curl, .NET and MCP SDK name. recipe.adoc: only surl-smoke-test-every-listener-in-csharp names a renamed function (`Smoke` → `SmokeAsync`, twice); the "Smoke-Testing" headings are unchanged. recipe.yml not changed. lint.py: 0 findings; verify.py -j 3 (pins .rel/p31, 83 GB free beforehand): all 14 verified (.rel/verify-0335.log); build.py --only for all 14: exit 0. Fresh reviewer: accept, Factory/Reviews/reflow-async-names-06-10-running-in-ci-and-scripts.md, no fixes. mcp.json, run.sh and run.ps1 show as modified only because the build rewrote their line endings; left alone. No defaults taken. Nothing staged or committed.
- 2026-12-08 02:16 lane-1: verify 14 recipes: 14 verified
- 2026-12-08 02:16 lane-1: reflow review of 14 recipes: a separate reviewer run started
- 2026-12-08 02:18 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 02:18 lane-1: gates passed; done
