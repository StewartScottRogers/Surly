# Name the Task-returning local functions of part 6, running in ci and scripts, with the Async suffix (14 recipes)
key: reflow-async-names-06-10-running-in-ci-and-scripts
kind: reflow
recipes: [curl-build-test-urls-safely, curl-check-what-a-build-supports, surl-keep-the-server-log-for-a-failed-run-from-an-agent, surl-keep-the-server-log-for-a-failed-run-in-csharp, surl-repeat-a-failure-with-a-fixed-seed-from-an-agent, surl-repeat-a-failure-with-a-fixed-seed-in-csharp, surl-run-a-test-server-in-ci-from-an-agent, surl-run-a-test-server-in-ci-in-csharp, surl-run-tests-in-parallel-without-clashes-from-an-agent, surl-run-tests-in-parallel-without-clashes-in-csharp, surl-send-server-logs-to-test-output, surl-smoke-test-every-listener-from-an-agent, surl-smoke-test-every-listener-in-csharp, surl-stop-servers-cleanly-in-teardown]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/10-running-in-ci-and-scripts`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
