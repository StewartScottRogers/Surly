<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-05-06-securing-the-new-protocols

Verdict: accept

1. All ten recipes: the change only adds the `Async` suffix to awaitable local functions and their call sites. Signatures, bodies, arguments, comments and order are unchanged, so nothing a program does or prints changed, and every recipe.yml expectation still holds. No `#:package` line, Surl or Curl API name (`SurlServer.StartAsync`, `Messages.EnqueueAsync`, `SendAsync`, `CallToolAsync`), or test framework is touched; these recipes have no tests.
2. amqps-log-in-over-tls-from-an-agent, program.cs: `StartHost`, `PublishAndReadBack`, `WaitForMessageOnQueue` and `RunCurl` became `StartHostAsync`, `PublishAndReadBackAsync`, `WaitForMessageOnQueueAsync` and `RunCurlAsync`. All call sites are updated. `CommonCurlArguments` and `ReportRefusedPublish` are synchronous and rightly keep their names.
3. amqps-log-in-over-tls-in-csharp, program.cs: `ReadOneMessage` became `ReadOneMessageAsync` in the switch and the definition. `OptionsTrustingCertificate` is synchronous and unchanged. recipe.adoc names only library types and members, not the local function, so it needs no change.
4. coaps-serve-over-dtls-from-an-agent, serve-over-dtls.cs: `ReadWithTransferTool` and `ReadWithCurlTool` became `ReadWithTransferToolAsync` and `ReadWithCurlToolAsync`. mcp-require-a-login-for-tools-from-an-agent, require-a-token.cs: `AskWithTransferTool` and `AskWithCurlTool` became `AskWithTransferToolAsync` and `AskWithCurlToolAsync`. Both files also renamed `StartHost` to `StartHostAsync`. The ternaries choosing between the two tools are single-level, which the skill allows.
5. grpcs-call-over-tls-from-an-agent, rediss-log-in-over-tls-from-an-agent, signalrs-log-in-to-a-hub-from-an-agent, socketio-log-in-to-a-namespace-from-an-agent, stomps-log-in-over-tls-from-an-agent (program.cs) and xmpp-watch-a-login-from-an-agent (watch-login.cs): only `StartHost` became `StartHostAsync`.

Searches found no stale old name in any .cs, .adoc, .yml or script in the ten folders, and no awaitable local function still lacks the suffix.

Not changed by this review: the nine `mcp.json` files in the from-an-agent folders show as modified, but the diff is line endings only, with no content change. They look like a side effect of a verify run, not part of the rename. Leave them out of the reflow commit, or let Git normalise them.

No fixes were made.
