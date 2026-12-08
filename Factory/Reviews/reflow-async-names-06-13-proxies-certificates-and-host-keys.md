<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-13-proxies-certificates-and-host-keys

Verdict: accept

1. All nine recipes, every changed `.cs` file: the diff is 91 lines changed, 91 lines out. Every change adds the `Async` suffix to a local function that returns `Task`, at its declaration and at every call. No statement, argument, string, condition or return value changed, and no lines were added or removed. So nothing a program does or prints changed, and the expectations in recipe.yml still hold.
2. All nine recipes: none of the old names is left in any `.cs`, `recipe.adoc` or `.yml` file in the chapter. The one exception is `RequestHeadsReceivedBy` in `http-prove-a-client-uses-its-proxy-in-csharp/program.cs`. It stays as it is because it is synchronous and returns `IEnumerable<string>`. Its `-from-an-agent` counterpart awaits, so it correctly became `RequestHeadsReceivedByAsync`.
3. `https-trust-a-test-ca-end-to-end-in-csharp`, `sftp-keep-a-pinned-host-key-across-restarts-in-csharp` and `socks5-reach-test-services-through-socks-in-csharp`, `recipe.adoc`: the only `...Async` names in the prose are Surl and Curl API members (`WaitForEventAsync`, `ListMessagesAsync`, `CurlClient.SendAsync`, `StartAsync`, `SendAsync`). None of them is a renamed local function, so the prose still matches the code. The recipe.adoc files include code only through `.generated/solution.adoc`, with no line ranges, so the renames cannot shift an include.
4. All nine recipes: the `#:package` lines, `using` directives, MCP tool names and Surl and Curl API calls are unchanged. None of these programs uses MSTest.
5. Skill check: the new names follow the .NET convention for asynchronous methods and keep the domain names (`FetchWithPinAsync`, `CountAnnMessagesOnceDeliveredAsync`). This change adds no new departure from human-readable-csharp.
6. The `mcp.json` files in the four `-from-an-agent` recipes show as modified, but their content diff is empty: only the line endings changed. They are not part of this reflow.

No fixes made.
