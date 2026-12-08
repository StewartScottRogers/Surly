# Name the Task-returning local functions of part 5, one bus many protocols, with the Async suffix (7 recipes)
key: reflow-async-names-05-05-one-bus-many-protocols
kind: reflow
recipes: [kafka-read-records-over-mqtt-from-an-agent, kafka-read-records-over-mqtt-in-csharp, mqtt-restore-the-bus-between-tests-from-an-agent, nats-join-two-names-with-a-topic-map-from-an-agent, nats-join-two-names-with-a-topic-map-in-csharp, stomp-send-and-read-over-mqtt-from-an-agent, stomp-send-and-read-over-mqtt-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/05-one-bus-many-protocols`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 23:42 lane-1: started as author
- 2026-12-07 lane-1 (author): renamed 48 Task-returning local functions to end in Async across the seven programs (e.g. StartHostAsync, RunCurlAsync, CallSurlToolAsync, CallServerToolAsync, ReadRetainedTextAsync, SendAsync, ReadAsync, FetchAsync, PublishAsync, SubscribeAsync), every call updated, plus one comment in kafka-read-records-over-mqtt-from-an-agent/kafka-to-mqtt.cs that names CallSurlToolAsync; renames touched bare identifiers only, so SDK members (client.SendAsync, CallToolAsync, ReadLogAsync) are unchanged. 178 lines out, 178 in; no recipe.adoc names a local function, so none changed; recipe.yml untouched. lint.py 0 findings; verify.py all seven verified (pins .rel/p31: Surl v0.1.18, Curl v0.4.0-preview.15, win-x64); build.py --only all seven clean. build.py rewrote four mcp.json files with CRLF line endings only; restored with git checkout. Fresh reviewer: Factory/Reviews/reflow-async-names-05-05-one-bus-many-protocols.md, verdict accept, no fixes. Note from review: in the stomp recipes the local SendAsync shares its name with CurlClient.SendAsync; allowed by the rule, left. No defaults taken. Nothing staged or committed.
- 2026-12-07 23:47 lane-1: verify 7 recipes: 7 verified
- 2026-12-07 23:47 lane-1: reflow review of 7 recipes: a separate reviewer run started
- 2026-12-07 23:48 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 23:49 lane-1: verify 7 recipes: 7 verified
- 2026-12-07 23:49 lane-1: gates passed; done
