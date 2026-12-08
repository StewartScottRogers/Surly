# Name the Task-returning local functions of part 6, seeding and resetting between tests, with the Async suffix (15 recipes)
key: reflow-async-names-06-03-seeding-and-resetting-between-tests
kind: reflow
recipes: [amqp-check-what-a-queue-still-holds, amqp-seed-a-queue-and-browse-what-is-left, http-restore-a-snapshot-before-each-test, http-seed-a-site-from-fixture-files-from-an-agent, http-seed-a-site-from-fixture-files-in-csharp, http-snapshot-before-a-risky-step, mqtt-change-retained-config-mid-test-from-an-agent, mqtt-change-retained-config-mid-test-in-csharp, redis-seed-a-cache-for-a-test-from-an-agent, redis-seed-a-cache-for-a-test-in-csharp, surl-catch-a-seed-the-server-refuses, surl-reset-keys-directory-and-zones, surl-seed-a-mailbox-before-a-test-from-an-agent, surl-seed-a-mailbox-before-a-test-in-csharp, surl-seed-every-store-for-a-demo]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/03-seeding-and-resetting-between-tests`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 00:22 lane-2: started as author
- 2026-12-08 lane-2 (author): renamed every Task-returning local function in the 15 programs to end in `Async`, with every call and method-group use (e.g. `StartHostAsync`, `CurlAsync`, `SeedAsync`, `ShowAsync`, `SurlAsync`, `SurlAnswerAsync`, and `StartAsync` with its tuple return in mqtt-change-retained-config-mid-test-from-an-agent); names already ending in `Async` and every Surl, Curl, .NET and MCP SDK name kept. *.cs only, plus one recipe.adoc line: surl-reset-keys-directory-and-zones names `Show`, now `ShowAsync`; no other recipe.adoc names a renamed function. recipe.yml untouched. Gates against pins .rel/p31: lint 0 findings; verify 15 of 15 verified (.rel/verify-0328.log); build --only for all 15 clean (.rel/build-0328.log). Fresh reviewer: Factory/Reviews/reflow-async-names-06-03-seeding-and-resetting-between-tests.md, verdict accept, no fixes. No defaults taken. Nothing staged or committed.
- 2026-12-08 00:36 lane-2: verify 15 recipes: 15 verified
- 2026-12-08 00:36 lane-2: reflow review of 15 recipes: a separate reviewer run started
- 2026-12-08 00:38 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 00:38 lane-2: gates passed; done
