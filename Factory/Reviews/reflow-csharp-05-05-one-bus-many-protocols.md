<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-05-05-one-bus-many-protocols

Verdict: accept

I read all seven programs against `git diff` and the human-readable-csharp skill. Every change renames, extracts a method or splits a long line. No output string, argument, tool name, JSON key or exit code changed. The `#:package` lines and the Surl and Curl API calls are untouched, and none of these recipes has MSTest. No recipe.adoc names a program local or method: the backticked `kafka`, `mqtt5`, `stomp` and `mqtt` in the prose are URL schemes. I made no fixes.

I re-ran five cases with the p29 pins (Surl v0.1.17, Curl v0.4.0-preview.13). Each printed exactly the stdout and exit code that its recipe.yml expects:

- nats-join-two-names-with-a-topic-map-from-an-agent: `forth` and `back`
- stomp-send-and-read-over-mqtt-in-csharp: `transfer`
- mqtt-restore-the-bus-between-tests-from-an-agent: `twice`
- kafka-read-records-over-mqtt-in-csharp: `names`

## Findings

1. nats-join-two-names-with-a-topic-map-from-an-agent, map-topics.cs. The MQTT subscriber's output used to be cut at the fixed offsets `written[2..17]`. It is now cut at the topic length read from the first two characters. This changes the logic, not only the layout, so I re-ran `forth`. It still prints `topic shop/orders/new, payload paid`. The new code matches what the recipe.adoc says (the topic's length in two bytes). No change needed.
2. nats-join-two-names-with-a-topic-map-from-an-agent, map-topics.cs. The three copies of the `wait_for_event` call are now one method, `WaitForTheBusToChange(string? topic)`. It sends the arguments in the same order as before: `server_id`, `kinds`, `store`, then `name` (left out for `nomap`), then `timeout_ms`. No change needed.
3. stomp-send-and-read-over-mqtt-in-csharp, program.cs. The loop in `WaitForEndsAsync` now checks the ten-second limit before it checks whether every exchange has ended. The old loop checked them the other way round. The loop prints nothing and always returns, so the observable behaviour is the same, and `transfer` passes. No change needed.
4. mqtt-restore-the-bus-between-tests-from-an-agent and kafka-read-records-over-mqtt-from-an-agent. Every call that used to pass `server_id` itself now goes through a helper that adds it (`CallServerTool` or `CallSurlTool`). The two calls whose tool error is printed (`restore_server` for `unknown` and `dropped`, and `read_log` of `shop.orders`) still call `CallToolAsync` directly, and a comment says why. No change needed.
5. Nit, no change. kafka-read-records-over-mqtt-in-csharp, kafka-to-mqtt.cs, keeps `AllowAnonymous = scenario != "no-anonymous"` inline. The agent version of the same recipe names this test `shouldAllowAnonymous`. `ReadRetainedText` returns `string?` in mqtt-restore-the-bus-between-tests-from-an-agent but `string` in the nats agent program. Both are small inconsistencies between sibling programs, and neither breaks the skill.
