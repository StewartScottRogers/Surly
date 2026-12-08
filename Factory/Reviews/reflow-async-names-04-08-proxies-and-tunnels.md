<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-04-08-proxies-and-tunnels

Verdict: accept

1. All 14 recipes, every changed `*.cs` file: the only change is the `Async` suffix on each awaited local function, at its declaration and at every call site (for example `StartHost` → `StartHostAsync` in all seven `-from-an-agent` programs, `Fetch` → `FetchAsync` in five `-in-csharp` programs, and `RunCurl` → `RunCurlAsync` in `http-require-a-proxy-login-from-an-agent/proxy-login.cs`). No string literal, argument, control flow or output line changed. The diff is 110 lines removed and 110 added, all renames.
2. No missed renames: every `async Task`/`async Task<T>` local function in the 14 programs now ends in `Async`, and none of the old names is left in any `.cs`, `recipe.adoc` or `.generated` file. `http-require-a-proxy-login-in-csharp/proxy-login.cs` keeps `ShowJudgedLogins()` without the suffix, which is right because it is a synchronous `void` method. Nothing uses `nameof`, so no printed text depends on a renamed name.
3. Surl and Curl API names are untouched (`SendAsync`, `StartAsync`, `StopAsync`, `CurlClientOptions`, `SurlServerOptions` and the MCP tool names), and so are the `#:package` lines. These recipes have no MSTest code, and no test line changed.
4. recipe.adoc: none of the 14 recipe.adoc files names a renamed local function; they name only library types, members and tool names, which still match the programs. No prose change is needed.
5. Verification: each of the 14 recipes (and their 7 shell siblings) has a fresh `verified.yml` dated 2026-12-07 with `status: verified`, and no case is `fail`. That covers every case in `recipe.yml`, so output is unchanged. The `mcp.json` files appear as modified only because of CRLF line endings; with line endings ignored the diff is empty. They are outside this review.

No fixes made.
