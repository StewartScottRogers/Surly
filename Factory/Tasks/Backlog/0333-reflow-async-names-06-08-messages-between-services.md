# Name the Task-returning local functions of part 6, messages between services, with the Async suffix (15 recipes)
key: reflow-async-names-06-08-messages-between-services
kind: reflow
recipes: [amqp-process-a-work-queue-end-to-end-from-an-agent, amqp-process-a-work-queue-end-to-end-in-csharp, kafka-check-a-consumer-saw-every-record, kafka-read-a-topic-log-after-a-test, mqtt-check-retained-state-after-a-run, mqtt-test-a-sensor-to-alert-flow-from-an-agent, mqtt-test-a-sensor-to-alert-flow-in-csharp, nats-stand-in-for-a-service-from-an-agent, nats-stand-in-for-a-service-in-csharp, redis-test-a-session-that-expires-from-an-agent, redis-test-a-session-that-expires-in-csharp, signalr-test-a-notification-client, stomp-join-a-topic-across-two-protocols-from-an-agent, stomp-join-a-topic-across-two-protocols-in-csharp, ws-test-a-chat-round-trip]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/08-messages-between-services`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
