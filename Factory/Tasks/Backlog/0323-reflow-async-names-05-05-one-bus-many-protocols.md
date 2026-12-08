# Name the Task-returning local functions of part 5, one bus many protocols, with the Async suffix (7 recipes)
key: reflow-async-names-05-05-one-bus-many-protocols
kind: reflow
recipes: [kafka-read-records-over-mqtt-from-an-agent, kafka-read-records-over-mqtt-in-csharp, mqtt-restore-the-bus-between-tests-from-an-agent, nats-join-two-names-with-a-topic-map-from-an-agent, nats-join-two-names-with-a-topic-map-in-csharp, stomp-send-and-read-over-mqtt-from-an-agent, stomp-send-and-read-over-mqtt-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/05-one-bus-many-protocols`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
