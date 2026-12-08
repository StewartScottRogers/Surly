# Name the Task-returning local functions of part 4, hooks and custom servers, with the Async suffix (4 recipes)
key: reflow-async-names-04-06-hooks-and-custom-servers
kind: reflow
recipes: [http-catch-a-hook-that-fails, http-change-an-answer-per-request, smtp-collect-mail-with-an-event-callback, surl-serve-your-own-protocol-in-process]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/06-hooks-and-custom-servers`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 22:14 lane-1: started as author
- 2026-12-07 lane-1: added the `Async` suffix to 37 Task/ValueTask-returning functions in 4 programs: http-catch-a-hook-that-fails 8, http-change-an-answer-per-request 6 (including `DecideTheAnswerAsync`, which returns `ValueTask<SurlFault>` and is not async), smtp-collect-mail-with-an-event-callback 15, and surl-serve-your-own-protocol-in-process 8 (including `EchoServer`'s `AnswerEachCompleteLineAsync` and `SendLineAsync`). Every call site was renamed too. `ServeAsync` (a Surl interface method) was left as it is. The diff only adds `Async`: no string literal or output changed. No `recipe.adoc` or `recipe.yml` names these functions, so neither changed. Gates against pins p31: `lint.py` found 0 findings; `verify.py` verified all 4; `build.py --only` for the 4 keys exited 0 (`.rel/build-0315.log`). The fresh reviewer gave `accept` with no fixes (`Factory/Reviews/reflow-async-names-04-06-hooks-and-custom-servers.md`). The untracked `verified.yml` files were written by `verify.py`. No defaults taken. Nothing staged or committed.
- 2026-12-07 22:20 lane-1: verify 4 recipes: 4 verified
- 2026-12-07 22:20 lane-1: reflow review of 4 recipes: a separate reviewer run started
- 2026-12-07 22:21 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 22:21 lane-1: gates passed; done
