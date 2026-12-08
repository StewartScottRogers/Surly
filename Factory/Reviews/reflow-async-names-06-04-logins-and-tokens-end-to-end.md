<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-04-logins-and-tokens-end-to-end

Verdict: accept

1. All 17 recipes, every changed `*.cs` file: the diff is 264 lines removed and 264 added, and each added line is its removed line with `Async` added to a name. Taking `Async` back off every added line gives the old lines exactly. No logic, literal, output string, exit code, `#:package` line or MSTest attribute changed.
2. All 17 recipes: every renamed name is a local function the program declares, returning `Task` or `Task<T>` (for example `StartHostAsync`, `CurlAsync`, `RunLoginFlowAsync`, `CallAccountToolAsync`, `FetchOverHttpsAsync`, `WaitForEveryLoginAsync`). No Surl or Curl API name was touched; calls such as `SendAsync`, `ResetAsync`, `WaitForEventAsync`, `ListAsync` and `ReadMessageAsync` are as before.
3. All 17 recipes: no method returning `Task` or `ValueTask` is left without the `Async` suffix, so the reflow is complete for this chapter.
4. `imap-log-in-to-mail-with-a-token-in-csharp/token-mail.cs`: `Send(...)` keeps its name. That is correct: it builds a `CurlRequest` and is not asynchronous. `http-test-an-httpclient-app-against-surl/app-test.cs`: `PrintRecordedLogins()` keeps its name for the same reason.
5. All 17 recipes, `recipe.adoc`: no prose names a local function, old or new. The names the prose uses (`SendAsync`, `ResetAsync`, `WaitForEventAsync`, `ListAsync`, `ReadMessageAsync`) are library API names and still match. No `recipe.adoc` or `recipe.yml` changed, and the expected output in `recipe.yml` is unaffected, since nothing printed changed.

No fixes were made. This review did not build or run the recipes; the check rests on the line-by-line diff comparison in finding 1.
