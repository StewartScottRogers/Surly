<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-05-05-one-bus-many-protocols

Verdict: accept with fixes

1. All seven recipes (`kafka-to-mqtt.cs` ×2, `restore-bus.cs`, `map-topics.cs` ×2, `program.cs` ×2): the change is a rename of the programs' own async local and static functions to the `Async` suffix (`StartHost` → `StartHostAsync`, `RunCurl` → `RunCurlAsync`, `CallSurlTool`/`CallServerTool` → `…Async`, `Send`/`Read`/`Fetch`/`Subscribe`/`Publish`/`Produce` → `…Async`, and the named steps such as `ReadTheStoreUnderEachSpellingAsync`, `PublishOverMqttUntilTheNatsSubscriberHasItAsync`). Every definition and call site moved together; no async local function is left without the suffix. No string literal, argument, control flow or console output changed, so recipe.yml's expectations still hold.
2. kafka-read-records-over-mqtt-from-an-agent, `kafka-to-mqtt.cs`: the one comment naming a function ("rather than through CallSurlToolAsync") was updated with it. Correct.
3. All seven `recipe.adoc` files: none names any of the renamed functions (checked for every old name, with and without backticks); the only `…Async` names in prose (`SendAsync`, `StartAsync` in nats-join-two-names-with-a-topic-map-in-csharp) are Curl and Surl API names, which are unchanged. No edit needed.
4. Surl and Curl API names (`CallToolAsync`, `SendAsync`, `ReadLogAsync`, `McpClient.CreateAsync`, …), the `#:package` lines and the MCP tool names are untouched. None of these recipes contains MSTest code.
5. Fix made — stomp-send-and-read-over-mqtt-in-csharp, `program.cs` line 130: `var waited = Stopwatch.StartNew();` became `Stopwatch waited = Stopwatch.StartNew();`, since the skill keeps `var` for a visible `new`. This line was outside the rename and was there before it; behaviour is the same.
6. The `mcp.json` files in the four from-an-agent folders show as modified only by line endings (CRLF); there is no content change. Not part of this reflow and left alone.
