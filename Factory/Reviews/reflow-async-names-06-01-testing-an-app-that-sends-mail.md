<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-01-testing-an-app-that-sends-mail

Verdict: accept with fixes

Scope: the 17 recipes of Part 6, chapter 1, named in the task. The change gives every local `async` function in the 17 programs an `Async` suffix and updates every call site. Nothing else changed.

1. All 17 recipes, every `*.cs`: each change only renames a local `async Task`/`async ValueTask` function to end in `Async`, with its call sites, for example `StartHost` to `StartHostAsync`, `Curl` to `CurlAsync`, `Fetch` to `FetchAsync`, `CollectDelivery` to `CollectDeliveryAsync` (passed as the `OnEvent` handler). No string literal, `Console.Write*` text, control flow, exit code, `#:package` line or `using` line changed. Nothing the programs print changed, so the expectations in recipe.yml still hold. No Surl or Curl API name changed (`CallToolAsync`, `CurlClient.SendAsync`, `server.Mail.*Async`, `server.Files.PutAsync` and the rest are as before). None of these programs uses MSTest.
2. All 17 recipes: no old name is left at a call site in any `.cs` file, and no `async` local function is left without the suffix. No recipe.adoc names any of the renamed functions, before or after the change, so no prose needed an update.
3. smtp-route-mail-through-aliases-in-csharp, `route-mail.cs`: **fixed.** The helper `Send` had become `SendAsync`, the same name as the `CurlClient.SendAsync` it calls at line 111. That compiles, but `await SendAsync(app, ...)` next to `client.SendAsync(mail, ...)` looked like the Curl.Api call, which goes against the skill's rule to name for domain intent. I renamed it `SendMailAsync` at the definition (line 103) and both call sites (lines 67, 71). This changes no behaviour or output, and recipe.adoc does not name it.
4. smtp-test-a-password-reset-mail-in-csharp, `reset-link.cs`: the existing helper `ReadAsync(CurlRequest)` (not part of this change) already had the suffix and its name is distinct from the API. No action.
5. Not checked: I did not rebuild or rerun the programs. The changes are only renames of local functions, every reference is updated, and the one fix follows the same pattern.
