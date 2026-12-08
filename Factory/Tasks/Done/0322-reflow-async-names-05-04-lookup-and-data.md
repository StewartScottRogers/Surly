# Name the Task-returning local functions of part 5, lookup and data, with the Async suffix (12 recipes)
key: reflow-async-names-05-04-lookup-and-data
kind: reflow
recipes: [dns-add-a-zone-from-an-agent, dns-read-answers-as-json-from-an-agent, dns-read-answers-as-json-in-csharp, dns-resolve-names-over-tls-from-an-agent, dns-resolve-names-over-tls-in-csharp, dns-seed-zones-for-a-test-class, dns-transfer-a-whole-zone-from-an-agent, redis-expire-a-key-from-an-agent, redis-expire-a-key-in-csharp, redis-keep-keys-apart-in-databases-from-an-agent, redis-keep-keys-apart-in-databases-in-csharp, redis-seed-keys-from-an-agent]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/04-lookup-and-data`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 23:32 lane-2: started as author
- 2026-12-07 23:50 lane-2 (author): renamed all 52 Task-returning local functions of the 12 programs to end in `Async` (for example `StartHost`→`StartHostAsync`, `Lookup`/`LookUp`→`LookupAsync`/`LookUpAsync`, `RunCurl`→`RunCurlAsync`, `SetKey`→`SetKeyAsync`, `TryStartServer`→`TryStartServerAsync`, `DescribeWhatATestSees`→`DescribeWhatATestSeesAsync`), with every call. Every one is `async Task`/`async Task<T>`; no ValueTask, and no names already ending in `Async` needed keeping. Surl, Curl, .NET and MCP SDK names untouched (`Task.Delay`, `ResetAsync`, `RestoreAsync` and the like). The diff is 188 lines out, 188 in, renames only; no `recipe.yml` changed. No `recipe.adoc` names a renamed function, so none changed. Gates against `.rel/p31` (Surl v0.1.18, Curl v0.4.0-preview.15), Windows: `lint.py <keys>` 0 findings; `verify.py <keys>` 12 of 12 verified; `build.py --only` each key rendered. 83 GB free before verify. The build rewrote the agent recipes' `mcp.json` with Windows line endings; `git diff` shows no content change. The untracked `verified.yml` files of the console and other recipes in this chapter are not this task's. Fresh reviewer: left to the runner, as the reflow gate says (Acceptance box 4 stays open until it writes `Factory/Reviews/reflow-async-names-05-04-lookup-and-data.md`). No default taken. Nothing staged or committed.
- 2026-12-07 23:40 lane-2: verify 12 recipes: 12 verified
- 2026-12-07 23:40 lane-2: reflow review of 12 recipes: a separate reviewer run started
- 2026-12-07 23:42 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 23:42 lane-2: gates passed; done
