<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-05-02-messaging

Verdict: accept

No fixes were made.

1. All 19 recipes, every changed `*.cs` file (`program.cs`, `replay.cs`, `share.cs`, `discover.cs`): with `Async` stripped, every changed line is byte-for-byte the same as before. Line counts match (439 insertions, 439 deletions). The change adds the `Async` suffix to local functions and their call sites, and nothing else. No string literals, output, control flow or arguments changed, so what each program does and prints is unchanged, and the `recipe.yml` expectations still hold.
2. All 19 recipes: every local function returning `Task`, `Task<T>` or `ValueTask` now ends in `Async`. No non-async function was given the suffix. No renamed name clashes with another declaration in the same file. No call to an old name is left in any `.cs` file.
3. Surl and Curl API names are untouched. Every qualified call in the changed lines (`surl.CallToolAsync`, `server.Messages.EnqueueAsync`, `broker.Messages.PublishAsync`, `CurlClient.SendAsync`) already had that name before. No `#:package` line, MSTest attribute or test code is in the diff.
4. All 19 `recipe.adoc` files: none uses an old local-function name. The backticked `*Async` names in the prose (`EnqueueAsync`, `PublishAsync`, `SendAsync`, `ReadLogAsync`, `WaitForEventAsync`, `StartAsync`, `BrowseQueueAsync`, `DisposeAsync`) are Surl, Curl or .NET API members, not the renamed locals, so they are still correct.
   - kafka-replay-a-topic-from-an-offset-in-csharp `replay.cs`: the local was renamed `Produce` → `ProduceAsync`, not `PublishAsync`, so `recipe.adoc`'s `PublishAsync` still points only to `SurlMessages.PublishAsync`.
   - mqtt5-refuse-a-publish-by-reason-code-in-csharp, mqtt5-subscribe-over-websocket-in-csharp and nats-log-in-with-a-token-in-csharp: each now has a local `PublishAsync`. Their `recipe.adoc` files name only `SendAsync` and `WaitForEventAsync`, so a reader cannot confuse them.
5. Skill check (human-readable-csharp): the new names follow the .NET convention for awaitable methods and say what each function does (`WaitUntilEnqueuedAsync`, `TakeJobsAcrossRestartsAsync`, `UpgradeByHandThenLogInAsync`). No new abbreviations, `var` uses, nesting or comments were added.
6. Noise, not part of the reflow: the ten `*-from-an-agent/mcp.json` files show as modified only because of CRLF line endings. Their content diff is empty. They should not be committed with this task.
