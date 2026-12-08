# Name the Task-returning local functions of part 6, messages between services, with the Async suffix (15 recipes)
key: reflow-async-names-06-08-messages-between-services
kind: reflow
recipes: [amqp-process-a-work-queue-end-to-end-from-an-agent, amqp-process-a-work-queue-end-to-end-in-csharp, kafka-check-a-consumer-saw-every-record, kafka-read-a-topic-log-after-a-test, mqtt-check-retained-state-after-a-run, mqtt-test-a-sensor-to-alert-flow-from-an-agent, mqtt-test-a-sensor-to-alert-flow-in-csharp, nats-stand-in-for-a-service-from-an-agent, nats-stand-in-for-a-service-in-csharp, redis-test-a-session-that-expires-from-an-agent, redis-test-a-session-that-expires-in-csharp, signalr-test-a-notification-client, stomp-join-a-topic-across-two-protocols-from-an-agent, stomp-join-a-topic-across-two-protocols-in-csharp, ws-test-a-chat-round-trip]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/08-messages-between-services`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 01:46 lane-1: started as author
- 2026-12-08 lane-1 (author): renamed 121 Task-returning local functions and methods to end in `Async`, with every call: amqp-process-a-work-queue-end-to-end-from-an-agent (13: StartServer, StopServer, RunCurl, QueueJobs, WaitUntilEnqueued, WaitForNextBusChange, RunWorker, BrowseJobs, BrowseQueueOnce, CheckQueueAndRecord, WaitForAcknowledgements, CountBusChanges, StartHost), amqp-process-a-work-queue-end-to-end-in-csharp (9), kafka-check-a-consumer-saw-every-record (11, incl. local Curl, Consume, Show), kafka-read-a-topic-log-after-a-test (9, incl. Read, Compare), mqtt-check-retained-state-after-a-run (4), mqtt-test-a-sensor-to-alert-flow-from-an-agent (12), mqtt-test-a-sensor-to-alert-flow-in-csharp (7), nats-stand-in-for-a-service-from-an-agent (4), nats-stand-in-for-a-service-in-csharp (5), redis-test-a-session-that-expires-from-an-agent (8), redis-test-a-session-that-expires-in-csharp (7, incl. Fetch), signalr-test-a-notification-client (11, incl. the private method ReadNextNotification; ConnectAsync, NextAsync, DisposeAsync already ended in Async), stomp-join-a-topic-across-two-protocols-from-an-agent (9, incl. local Curl, Join, Send, WaitFor), stomp-join-a-topic-across-two-protocols-in-csharp (8), ws-test-a-chat-round-trip (4). 347 lines changed, *.cs only, equal insertions and deletions; calls on other objects (`string.Join`, `reader.Read`) untouched, no string literal or comment changed. No recipe.adoc names a renamed function, so none changed; recipe.yml untouched. Seven mcp.json files show line-ending churn from verify only (no content change with --ignore-cr-at-eol). Gates against pins .rel/p31: lint 0 findings; verify all 15 verified; build --only clean. The fresh reviewer is the runner's (Policy Gates, reflow), so the fourth box waits for it. No defaults taken. Nothing staged or committed.
- 2026-12-08 01:58 lane-1: verify 15 recipes: 15 verified
- 2026-12-08 01:58 lane-1: reflow review of 15 recipes: a separate reviewer run started
- 2026-12-08 01:59 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 01:59 lane-1: gates passed; done
