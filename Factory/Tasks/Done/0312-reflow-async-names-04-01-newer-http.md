# Name the Task-returning local functions of part 4, newer http, with the Async suffix (6 recipes)
key: reflow-async-names-04-01-newer-http
kind: reflow
recipes: [http-multiplex-requests-over-http2-from-an-agent, http-multiplex-requests-over-http2-in-csharp, https-fall-back-when-http3-is-missing-from-an-agent, https-fall-back-when-http3-is-missing-in-csharp, https-move-a-client-to-http3-from-an-agent, https-move-a-client-to-http3-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/01-newer-http`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 21:43 lane-2: started as author
- 2026-12-07 lane-2 (author): renamed 16 Task/ValueTask-returning local functions to the Async suffix across the 6 programs (StartHostAsync, CompareParallelWithOneAfterAnotherAsync, TimeFiveFilesAsync, FetchFiveFilesAsync, ConnectionsTheServerAcceptedAsync, WarmUpCurlApiAsync, CompareWithOneAfterAnotherAsync, FetchFileAsync, StartHttpsAsync, StartHttpsAndTftpOnOnePortNumberAsync, ReportWhatTheTftpListenerTookAsync, AskForHttp3Async, FetchAndReportAsync, DidServerSeeQuicAsync, IsNewestExchangeQuicAsync, PrintSavedAltSvcEntriesAsync), declarations and calls only; 58 lines changed. No recipe.adoc names a local function, so none changed; recipe.yml unchanged. First fresh review sent back for AskForHttp3 (author's search pattern skipped names with digits); fixed, then a second fresh reviewer accepted (Factory/Reviews/reflow-async-names-04-01-newer-http.md). Gates: lint.py 0 findings; verify.py all 6 verified (.rel/verify-0312.log; fallback-in-csharp re-verified after the fix, .rel/verify-0312-b.log); build.py --only the 6 keys exit 0 (.rel/build-0312.log). No defaults taken. Nothing staged or committed.
- 2026-12-07 21:51 lane-2: verify 6 recipes: 6 verified
- 2026-12-07 21:51 lane-2: reflow review of 6 recipes: a separate reviewer run started
- 2026-12-07 21:52 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 21:52 lane-2: gates passed; done
