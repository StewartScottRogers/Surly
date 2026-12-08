# Name the Task-returning local functions of part 4, diagnosing from recorded exchanges, with the Async suffix (5 recipes)
key: reflow-async-names-04-09-diagnosing-from-recorded-exchanges
kind: reflow
recipes: [ftp-find-what-an-upload-left-from-an-agent, http-find-a-slow-path-from-an-agent, http-find-the-malformed-request-from-an-agent, http-see-what-went-through-a-proxy-from-an-agent, http-tell-a-client-bug-from-a-fault-from-an-agent]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 22:38 lane-1: started as author
- 2026-12-07 lane-1 (author): renamed 26 Task-returning local functions to end in `Async`, with every call: ftp-find-what-an-upload-left-from-an-agent (StartHost, RunTheUploadJob, ListTheTargetFolders, CountMissingFiles, PrintWrittenFiles), http-find-a-slow-path-from-an-agent (StartHost, WarmUpTheTransferEngine, RunTheTests, WaitForEveryExchangeToEnd, GetTimingEvents, TimeEachExchange), http-find-the-malformed-request-from-an-agent (StartHost, RunClient, WaitForEveryExchangeToEnd, CountEvents, PrintRefusedRequestsAndCountMalformed), http-see-what-went-through-a-proxy-from-an-agent (StartHost, RunAppRequest, WaitForEveryExchangeToEnd, CountEvents, PrintWhatWentThroughTheProxy, PrintWhatTheOtherHostReceived), http-tell-a-client-bug-from-a-fault-from-an-agent (StartHost, FetchAsTheClient, WaitForEveryExchangeToEnd, EventsOf, JudgeEveryFailedExchange, PrintRemainingFaults). 62 lines changed, *.cs only; no recipe.adoc names a renamed function, so none changed; recipe.yml untouched. mcp.json shows line-ending churn from verify only, no content change. Gates against pins .rel/p31: lint 0 findings; verify all 5 verified; build --only clean. Fresh reviewer: Factory/Reviews/reflow-async-names-04-09-diagnosing-from-recorded-exchanges.md, verdict accept. No defaults taken. Nothing staged or committed.
- 2026-12-07 22:42 lane-1: verify 5 recipes: 5 verified
- 2026-12-07 22:42 lane-1: reflow review of 5 recipes: a separate reviewer run started
- 2026-12-07 22:43 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 22:43 lane-1: gates passed; done
