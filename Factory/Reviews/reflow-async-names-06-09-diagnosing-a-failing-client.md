<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-09-diagnosing-a-failing-client

Verdict: accept

The change is a rename only: every local or static method that returns `Task` or `Task<T>` gains the `Async` suffix, with every call site renamed to match. 95 lines added and 95 removed, across 11 programs. No string literal, argument, control flow, `#:package` line, `using`, Surl or Curl API name, or test changed. No program prints anything new, so recipe.yml's expectations still hold. No fixes were made.

1. All 11 recipes, every `*.cs`: no `async Task` method is left without the `Async` suffix. No call site still uses an old name, so every program still compiles as it did. Checked by grep over the declarations and the old names.
2. http-find-the-request-that-failed-in-csharp/find-failed-request.cs: `WalkExchange` and `ReportFailure` keep their names. That is correct: here they are synchronous `void` methods, unlike their `Async` namesakes in http-find-the-request-that-failed-from-an-agent/find-failed-request.cs.
3. surl-summarise-a-test-run-from-events/summarise.cs: `CountEvents` keeps its name. That is correct: it is a synchronous expression-bodied method over the events already read.
4. recipe.adoc in all 11 recipes: none names a renamed program method. The only `…Async` names in the prose are API names (`CurlClient.SendAsync`, `SendAsync`, `server.WaitForEventAsync`), and they are unchanged. Nothing to update. The `.generated/solution.adoc` files are regenerated from the programs and need no hand edit.
5. http-diagnose-a-login-loop/why-401.cs, `EventsAsync` and `NewExchangesAsync` (nit, not fixed): the skill asks for verb-led domain names, such as `ReadEventsAsync` and `ReadNewExchangesAsync`. The names were nouns before the change too, and this task is the async suffix only, so they are left as they are.
6. Seven recipes, mcp.json (`git status` shows them as modified): `git diff` shows no content change, only line endings (CRLF). These files are not part of this change.
