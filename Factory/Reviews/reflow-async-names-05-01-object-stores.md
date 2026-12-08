<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-05-01-object-stores

Verdict: accept

No fixes were made.

1. All 16 recipes, every changed `.cs` file (`program.cs`; `list-tags.cs` in both `oci-list-tags-with-a-registry-token-*`): a word-level diff shows the change is only renames. Each awaited local function gets the `Async` suffix, at its declaration and at every call (for example `StartHost` to `StartHostAsync`, `Fetch` to `FetchAsync`, `Send` to `SendAsync`, `ShowWhatTheServerAnswers` to `ShowWhatTheServerAnswersAsync`, `UploadInParts` to `UploadInPartsAsync`). No string literal, URL, argument, header, status or printed text changed, so behaviour and output match what recipe.yml expects.
2. All 16 recipes, `.cs`: no local function that returns `Task` or `ValueTask` still lacks the suffix, and no synchronous function was given it.
3. All 16 recipes, `.cs`: Surl and Curl API names (`CurlClient.SendAsync`, `CallToolAsync`, `CurlRequest`, `CurlAuthenticationOptions` and others), `#:package` lines, `using` lines and test attributes are unchanged. None of these recipes uses xUnit.
4. All 16 recipes, `recipe.adoc`: none of them names a renamed helper. The `SendAsync` that the C# recipes name is `CurlClient.SendAsync`, the Curl.Api method, which was already correct. No recipe.adoc needs a change.
5. The 8 `*-from-an-agent` recipes, `mcp.json`: git lists these as modified, but `git diff` shows no change to their content. Only the line endings (CRLF) differ, and this reflow did not cause that.
6. The changed programs, read against the skill: no `var` holds the result of a method call and no ternary is nested. The `Async` suffix makes it plain which calls must be awaited, as the skill's rule on naming by intent requires.
