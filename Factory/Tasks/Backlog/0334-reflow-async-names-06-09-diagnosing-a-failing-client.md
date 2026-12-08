# Name the Task-returning local functions of part 6, diagnosing a failing client, with the Async suffix (11 recipes)
key: reflow-async-names-06-09-diagnosing-a-failing-client
kind: reflow
recipes: [http-compare-a-good-and-a-bad-request-in-csharp, http-diagnose-a-client-from-its-exchanges, http-diagnose-a-login-loop, http-find-the-request-that-failed-from-an-agent, http-find-the-request-that-failed-in-csharp, http-find-which-client-sent-bad-requests, smtp-explain-why-mail-never-arrived, smtp-see-why-mail-was-refused-from-an-agent, smtp-see-why-mail-was-refused-in-csharp, surl-spot-a-truncated-recording, surl-summarise-a-test-run-from-events]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/09-diagnosing-a-failing-client`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
