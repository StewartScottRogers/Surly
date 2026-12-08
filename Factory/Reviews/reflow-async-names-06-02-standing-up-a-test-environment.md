<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-02-standing-up-a-test-environment

Verdict: accept

No fixes made.

1. All recipes, every `*.cs`: the change only adds an `Async` suffix to the program's own asynchronous local functions and private methods, plus their call sites. Nothing else changed. No string literal, `Console` output, exit code, `#:package` line, `using`, Surl or Curl API name (`SendAsync`, `CallToolAsync`, `WaitForEventAsync`, `ReadAsync`, and so on) or MCP tool name changed. None of the recipes use MSTest, and no test attributes were touched.
2. All recipes: every `async Task` or `Task`-returning method the programs declare now ends in `Async`. A search finds none left without the suffix. The renamed `SendAsync` helpers are `surl-add-an-account-per-test/account-per-test.cs`, `surl-share-one-server-across-a-test-class/class-fixture.cs` (`ShopApp`) and `surl-stand-up-mail-files-and-messages-in-csharp/test-environment.cs`. Each still calls `client.SendAsync(request, CancellationToken.None)` through member access, so the call does not resolve to the local helper, and behaviour is unchanged.
3. surl-hand-bound-ports-to-the-app-in-csharp, `recipe.adoc`: the prose now says `RunAppAsync`, matching `hand-ports.cs`. No other `recipe.adoc` in the chapter names any of the renamed helpers by their old names.
4. surl-clean-up-leftover-servers, `recipe.yml`: the expected `failure: CurlExit` is the `kind` field of curl-mcp's JSON answer, printed by `FetchAsync`. It is not the program's own name, so it correctly stays as it is.
5. All 15 recipes: `verified.yml` reads `status: verified`, dated 2026-12-08, and is newer than each program. `.generated/solution.adoc` shows the new names. The output therefore still matches each `recipe.yml`'s expectations.
6. Against the skill: the renames follow .NET's naming convention for asynchronous methods, and the names stay domain-phrased (`ShowWhatTheServerRecordedAsync`, `WaitForTheBrokerToEndTheConnectionAsync`). No skill rule is broken by the change.
