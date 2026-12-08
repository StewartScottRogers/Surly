# Name the Task-returning local functions of part 5, remote calls and streams, with the Async suffix (16 recipes)
key: reflow-async-names-05-03-remote-calls-and-streams
kind: reflow
recipes: [coap-watch-a-resource-change-from-an-agent, coap-watch-a-resource-change-in-csharp, grpc-call-with-a-proto-file-from-an-agent, grpc-call-with-a-proto-file-in-csharp, grpc-read-a-server-stream-from-an-agent, grpc-read-a-server-stream-in-csharp, grpc-test-a-failing-call-from-an-agent, grpc-test-a-failing-call-in-csharp, grpc-time-out-a-slow-call-from-an-agent, grpc-time-out-a-slow-call-in-csharp, mcp-start-an-mcp-server-as-a-program-from-an-agent, mcp-start-an-mcp-server-as-a-program-in-csharp, signalr-stream-items-from-a-hub-from-an-agent, signalr-stream-items-from-a-hub-in-csharp, webtransport-send-datagrams-and-streams-from-an-agent, webtransport-send-datagrams-and-streams-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/03-remote-calls-and-streams`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 23:19 lane-1: started as author
- 2026-12-07 lane-1 (author): renamed 62 Task-returning local functions to the `Async` suffix across the 16 programs, with every call (for example `StartHost`→`StartHostAsync` in the eight agent programs, `CallExpand`→`CallExpandAsync`, `CallTheHub`→`CallTheHubAsync`, `ReceiveHubMessage`→`ReceiveHubMessageAsync`, `Call`/`Attempt`→`CallAsync`/`AttemptAsync` in grpc-time-out-a-slow-call-in-csharp, the nested `Ask`→`AskAsync` in mcp-start-an-mcp-server-as-a-program-in-csharp). No program had a Task function already ending in `Async`; no name appeared in a string literal or comment, so no output changed. Diff is 203 lines out, 203 in, rename only; no `recipe.yml` touched. `recipe.adoc` changed in two places only: `ReceiveTheNextMessageAsync` (coap-watch-a-resource-change-in-csharp) and `AskAsync` (mcp-start-an-mcp-server-as-a-program-in-csharp). Gates against `.rel/p31` (Surl v0.1.18, Curl v0.4.0-preview.15), Windows: `lint.py <keys>` 0 findings; `verify.py <keys>` 16 of 16 verified (`.rel/verify-0321.log`); `build.py --only` each key rendered (`.rel/build-0321.log`). Free memory 82.8 GB before verify. The build rewrote the agent recipes' `mcp.json` with Windows line endings; `git diff --ignore-all-space` shows no content change. The fresh reviewer run is the runner's (ADR-0022). No default taken. Nothing staged or committed.
- 2026-12-07 23:29 lane-1: verify 16 recipes: 16 verified
- 2026-12-07 23:29 lane-1: reflow review of 16 recipes: a separate reviewer run started
- 2026-12-07 23:32 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 23:32 lane-1: gates passed; done
