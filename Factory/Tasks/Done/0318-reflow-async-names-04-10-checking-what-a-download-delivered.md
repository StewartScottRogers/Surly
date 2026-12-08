# Name the Task-returning local functions of part 4, checking what a download delivered, with the Async suffix (4 recipes)
key: reflow-async-names-04-10-checking-what-a-download-delivered
kind: reflow
recipes: [http-download-in-parallel-segments-from-an-agent, http-download-in-parallel-segments-in-csharp, http-verify-a-download-checksum-from-an-agent, http-verify-a-download-checksum-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/10-checking-what-a-download-delivered`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 22:43 lane-2: started as author
- 2026-12-07 23:05 lane-2 (author): renamed every Task-returning local function of the 4 programs to end in `Async`, with every call: segments.cs (from-an-agent) `StartHost`, `ShowTheRefusalOfARangePastTheEnd`, `FetchSegmentsWithOneCurlCall`, `FetchSegmentsWithATransferEach`, `WaitForTheRangesTheServerReceived`, `RangeLinesInTheServerRecord`, `MostConnectionsOpenAtOnce`, `Transfer` (also the method group in `ranges.Select(TransferAsync)`); segments.cs (in-csharp) `ShowTheRefusalOfARangePastTheEnd`, `FetchSegment` (method group in `Select`), `WaitForTheRangesTheServerReceived`; fetch-verified.cs (from-an-agent) `StartHost`, `FetchAgainAfterTheServedFileChanges`, `FetchAFileTheServerDoesNotHave`, `FetchVerified`; fetch-verified.cs (in-csharp) the same three plus `SaveWhileHashing`. Diff 49 lines out, 49 in, rename only; no `recipe.yml` touched; no `recipe.adoc` names any renamed function, so none changed. Gates against `.rel/p31` (Surl v0.1.18, Curl v0.4.0-preview.15), Windows: `lint.py <keys>` 0 findings; `verify.py <keys>` 4 of 4 verified (`.rel/verify-0318.log`); `build.py --only` each key rendered (`.rel/build-0318.log`). Free memory 77.4 GB before verify. The run rewrote the two agent recipes' `mcp.json` with CRLF only; restored with `git checkout`. Fresh reviewer left to the runner (Acceptance 4's review part). No default taken. Nothing staged or committed.
- 2026-12-07 22:45 lane-2: verify 4 recipes: 4 verified
- 2026-12-07 22:45 lane-2: reflow review of 4 recipes: a separate reviewer run started
- 2026-12-07 22:46 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 22:46 lane-2: gates passed; done
