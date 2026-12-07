# Reflow the C# of part 6, messages between services, for readability (15 recipes)
key: reflow-csharp-06-08-messages-between-services
kind: reflow
recipes: [amqp-process-a-work-queue-end-to-end-from-an-agent, amqp-process-a-work-queue-end-to-end-in-csharp, kafka-check-a-consumer-saw-every-record, kafka-read-a-topic-log-after-a-test, mqtt-check-retained-state-after-a-run, mqtt-test-a-sensor-to-alert-flow-from-an-agent, mqtt-test-a-sensor-to-alert-flow-in-csharp, nats-stand-in-for-a-service-from-an-agent, nats-stand-in-for-a-service-in-csharp, redis-test-a-session-that-expires-from-an-agent, redis-test-a-session-that-expires-in-csharp, signalr-test-a-notification-client, stomp-join-a-topic-across-two-protocols-from-an-agent, stomp-join-a-topic-across-two-protocols-in-csharp, ws-test-a-chat-round-trip]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/08-messages-between-services`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 11:44 lane-2: started as author
- 2026-12-07 lane-2 (author): rewrote all 15 programs under the human-readable-csharp skill (four parallel sub-runs A-D). Shared StartHost for the MCP hosts (as in 0296/0297); which/here/id/url and similar became chosenCase/scenario/workingFolder/serverId/natsUrl/brokerUrl; curl answer tuples became records (CurlAnswer, CurlRun, LogRecord); nested ternaries became Describe* methods or switch expressions (DescribeTimeLeft, DescribeFrame, DescribeKeptReading, StatusWrittenFor); compound-condition polling loops became named Wait*/Read*/Ask* methods with the same intervals and limits; each scenario moved into its own method with guard clauses; LINQ one operation per line. Names the adocs use kept (server, client, Join, Send, NextAsync, Curl, Consume, ReadLog, ReadAll, Show, Read, Text, Compare). Two new why-comments: the Received: lines left out of the sensor alert (both sensor programs) and why client one reads past the pings in signalr `two`. Printed lines, order and exit codes unchanged; git diff shows no change to any #:package/#:sdk/#:project or copyright line, no xUnit; only the 15 .cs files changed. recipe.adoc: no change needed (no adoc includes a .cs region or names a renamed identifier). lint.py <15 keys>: 0 findings. verify.py -j 1 on .rel/p29 (Surl v0.1.17, Curl v0.4.0-preview.13), Windows: 15 of 15 verified on the first run (.rel/verify-0300-A..D.log). build.py --only, once per key: exit 0 for all 15 (.rel/build-0300-A..D.log). Review box left for the runner's fresh reviewer. Defaults taken: none. Nothing staged or committed.
- 2026-12-07 11:53 lane-2: verify 15 recipes: 15 verified
- 2026-12-07 11:53 lane-2: reflow review of 15 recipes: a separate reviewer run started
- 2026-12-07 11:59 lane-2: reflow review written; the reviewer changed 5 recipe(s)
- 2026-12-07 12:02 lane-2: verify 15 recipes: 15 verified
- 2026-12-07 12:02 lane-2: gates passed; done
