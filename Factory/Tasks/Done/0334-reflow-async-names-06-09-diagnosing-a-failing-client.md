# Name the Task-returning local functions of part 6, diagnosing a failing client, with the Async suffix (11 recipes)
key: reflow-async-names-06-09-diagnosing-a-failing-client
kind: reflow
recipes: [http-compare-a-good-and-a-bad-request-in-csharp, http-diagnose-a-client-from-its-exchanges, http-diagnose-a-login-loop, http-find-the-request-that-failed-from-an-agent, http-find-the-request-that-failed-in-csharp, http-find-which-client-sent-bad-requests, smtp-explain-why-mail-never-arrived, smtp-see-why-mail-was-refused-from-an-agent, smtp-see-why-mail-was-refused-in-csharp, surl-spot-a-truncated-recording, surl-summarise-a-test-run-from-events]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/09-diagnosing-a-failing-client`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 01:59 lane-2: started as author
- 2026-12-08 lane-2: done. 34 Task-returning local functions renamed with the Async suffix across the 11 programs (95 lines, identifiers only; the diff with "Async" stripped is identical). No renamed name appears in recipe.adoc or recipe.yml, so neither changed. Synchronous helpers kept their names (`WalkExchange`/`ReportFailure` in the in-csharp recipe return void; `CountEvents` in summarise.cs). lint.py: 0 findings; verify.py (pins .rel/p31): all 11 verified; build.py --only for all 11: exit 0. Fresh reviewer: accept, Factory/Reviews/reflow-async-names-06-09-diagnosing-a-failing-client.md. mcp.json shows modified only because the build rewrote its line endings; left alone. No defaults taken. Nothing staged or committed.
- 2026-12-08 02:08 lane-2: verify 11 recipes: 11 verified
- 2026-12-08 02:08 lane-2: reflow review of 11 recipes: a separate reviewer run started
- 2026-12-08 02:09 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 02:09 lane-2: gates passed; done
