<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-03-05-logins-and-tls-from-code-and-agents

Verdict: accept with fixes

Both programs re-verified after the reviewer's fixes against the p29 pins (Surl v0.1.17, Curl v0.4.0-preview.13, ModelContextProtocol.Core 2.4.0): `http-add-an-account-from-an-agent` 9 of 9 cases pass, `https-serve-self-signed-in-process` 7 of 7. The `#:package` lines, the Surl.Api, Curl.Api and MCP tool names, and every printed string are unchanged. Neither recipe has tests, so MSTest does not apply.

1. http-add-an-account-from-an-agent, `accounts.cs`: behaviour is preserved. The `switch` statement became a `switch` expression that picks a scenario method. Each method starts only when it is picked, so calls run in the same order as before. The unknown-case path still prints `unknown case …` to stderr and exits 2 after the server starts, as before. The `(curl exit N)` line is built in the same order, and `ReportAccountCall` prints the same two forms.
2. http-add-an-account-from-an-agent, `accounts.cs` (fixed): the solution scenario's method name was `RefuseAddLetInRemoveAndRefuseBobAsync`, which reads as a run-on. Renamed it to `AddAndRemoveBobAsync`, in its definition and in the switch arm.
3. http-add-an-account-from-an-agent, `recipe.adoc`: still accurate. It says the program "keeps its `server_id` and its first `bound_urls` entry in two variables", which are now `serverId` and `serverUrl`. It names no C# identifiers the reflow renamed.
4. https-serve-self-signed-in-process, `login-over-tls.cs`: behaviour is preserved. The two server sections became methods. The self-signed server now ends with an `await using` declaration at the end of its method instead of a block. It is still disposed before the second server starts, and the temporary folder is still deleted after the second server stops. The new comment on `validFrom` explains a non-obvious choice, as the skill asks.
5. https-serve-self-signed-in-process, `login-over-tls.cs` (fixed): the first section named `helloUrl`, but the second built `$"{server.BoundUrl}hello.txt"` inline in the `FetchAsync` call. Added the same `helloUrl` local to the second section so both read alike. `recipe.adoc` ("`await using` stops each server at the end of its block") is still true: a method body is a block. No other prose names a renamed identifier.
