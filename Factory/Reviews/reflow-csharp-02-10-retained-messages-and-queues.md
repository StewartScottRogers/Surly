<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-10-retained-messages-and-queues

Verdict: accept with fixes

All eight programs were read against their `git diff` and recipe.yml. Every case keeps its call order, its tool-argument order, its printed text and its exit code. Each recipe has a fresh `verified.yml` (2026-12-07, every case passing). Every `#:package` line, every Surl and Curl API name, and every MCP tool name is unchanged, and there are no tests, so MSTest is not involved. The `mcp.json` diffs change line endings only.

## Fixes made

1. **mqtt-keep-a-retained-message-in-csharp/recipe.adoc**: the prose said `server.Messages` twice, but the program now calls its `SurlServer` `broker`. Changed both to `broker.Messages`.
2. **mqtt-keep-readings-across-restarts-in-csharp/recipe.adoc**: same problem, one occurrence. Changed `server.Messages` to `broker.Messages`.
3. **mqtt-subscribe-with-a-wildcard-in-csharp/recipe.adoc**: same problem, two occurrences. Changed `server.Messages` to `broker.Messages`.

## Findings checked, no change needed

4. **mqtt-keep-a-retained-message-from-an-agent/program.cs**: `SubscribeAndShowAsync` now reads `standardError` only when curl fails. The original read it every time, so this only removes a possible null dereference on success. The output is the same. `DescribeRetainedMessageAsync` now prints `text` through `GetString()` where the original interpolated the `JsonElement`. For a JSON string both give the same text.
5. **mqtt-keep-readings-across-restarts-in-csharp/program.cs** and **-from-an-agent/program.cs**: the single linear flow is now split into `PublishReadingsAsync`, a restart, and `ReadAfterRestartAsync`. The early-exit cases (`missing`, `closed`, `memory-holds`, `in-use`, `on-disk`) and `twice` (publish, restart, restart again) still run in the original order. Each broker is still disposed or stopped before its folder is deleted. The new comment on `\u0011`/`\u0014` (17 and 20, the topic lengths) is correct and explains why the code does this, as the skill asks.
6. **mqtt-subscribe-with-a-wildcard-from-an-agent/program.cs**: `ListSeededReadings` looks up `seededReadings` for both the received and the missed topics. The original `Join` did the same, so the output is unchanged, and the new name says what it does.
7. **surl-keep-a-queue-across-restarts-in-process/keep-queue.cs**: the restarted server is now an `await using` declaration, not a block. It is still disposed when `RunCaseAsync` returns, before the `finally` deletes the folder. The `nocreate` path still returns 1 if the enqueue is not refused, or if the queue turns up afterwards. Nit, left as is: `IsSecondServerRefusedAsync` also prints the refusal. A name starting with `Is` suggests a pure question, but the print belongs next to the exception it reads, so the structure is acceptable.
8. **surl-browse-a-queue-from-an-agent/browse.cs**: each call's dictionary keys keep their original order (`server_id` still last), so every answer printed and every `stdout-matches` pattern is unchanged. `ShowToolAnswerAsync` takes the label and the tool name separately, which keeps labels such as `browse_queue limit 2`.
9. **All programs, against the skill**: names describe the domain (`caseName`, `brokerUrl`, `serverId`, `lastSeenSequence`, `subscriberOutput`). `var` appears only next to `new`, and booleans read as questions. Nested ternaries and inline conditional expressions inside interpolations are gone. The `which`/`mode` switches have become named scenario methods. A few negated guards remain (`if (!wasRefused)`, `if (!wereJobsEnqueued)`). The skill allows them as early returns.
