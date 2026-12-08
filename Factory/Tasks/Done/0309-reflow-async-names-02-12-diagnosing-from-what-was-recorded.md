# Name the Task-returning local functions of part 2, diagnosing from what was recorded, with the Async suffix (14 recipes)
key: reflow-async-names-02-12-diagnosing-from-what-was-recorded
kind: reflow
recipes: [ftp-diagnose-a-refused-login-from-an-agent, ftp-find-uploads-under-a-folder, ftp-find-which-account-uploaded-a-file-from-an-agent, ftp-find-which-account-uploaded-a-file-in-csharp, http-diagnose-a-404-from-an-agent, http-find-the-client-that-misbehaved-from-an-agent, http-find-the-client-that-misbehaved-in-csharp, http-notice-dropped-exchanges, http-reproduce-a-bug-report-from-an-agent, http-tell-which-listener-was-used-from-an-agent, http-tell-which-listener-was-used-in-csharp, smtp-explain-why-mail-did-not-arrive-from-an-agent, smtp-see-exactly-what-an-app-sent-from-an-agent, smtp-see-exactly-what-an-app-sent-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/02-working-servers/chapters/12-diagnosing-from-what-was-recorded`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 21:03 lane-1: started as author
- 2026-12-07 21:15 lane-1 (author): renamed every Task-returning local function of the 14 programs to end in `Async` (for example `StartHost`→`StartHostAsync`, `Upload`→`UploadAsync`, `Events`→`EventsAsync`, `Get`→`GetAsync`, `Curl`→`CurlAsync`, `CallSurl`→`CallSurlAsync`, `Dialogue`→`DialogueAsync`), with every call; this includes `StoreChangesToTheExport` and `Replay`, which return a Task without `async`. `HttpMethod.Get` in http-notice-dropped-exchanges/dropped.cs was left alone. No ValueTask or Func<Task> helpers in these programs. The diff is 169 lines out and 169 in, all renames; no `recipe.yml` changed. No `recipe.adoc` names a renamed function, so none changed. (The word "Dialogue" in one title is prose, not the function.) Gates against `.rel/p31` (Surl v0.1.18, Curl v0.4.0-preview.15) on Windows: `lint.py <keys>` 0 findings; `verify.py -j 2 <keys>` 14 of 14 verified (`.rel/verify-0309.log`); `build.py --only` each key rendered (`.rel/build-0309.log`). 72 GB free before verify. Fresh reviewer: `Factory/Reviews/reflow-async-names-02-12-diagnosing-from-what-was-recorded.md`, verdict accept, no files changed. Its non-blocking nit about noun helper names (`EventsAsync`, `DialogueAsync`, `CurlAsync`) predates this task and is out of scope. The build rewrote the agent recipes' `mcp.json` with Windows line endings, with no content change. The untracked `verified.yml` of the four console recipes in this chapter predate this run and are not this task's. No default taken. Nothing staged or committed.
- 2026-12-07 21:17 lane-1: verify 14 recipes: 14 verified
- 2026-12-07 21:18 lane-1: reflow review of 14 recipes: a separate reviewer run started
- 2026-12-07 21:21 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 21:21 lane-1: gates passed; done
