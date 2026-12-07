<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-01-01-serving-files

Verdict: accept with fixes

Scope: the four programs below, read against the human-readable-csharp skill, the old versions (`git diff`), each recipe.yml's expectations and recipe.adoc. All four recipes carry a `verified.yml` dated 2026-12-06 with every case `pass` (Windows).

1. http-fetch-a-file-with-an-awkward-name-from-an-agent, `mcp.json`; http-serve-a-small-website-from-an-agent, `mcp.json`. **Fixed.** Both showed as modified, but the only change was CRLF line endings (`git diff --ignore-cr-at-eol` is empty). Restored to HEAD so the reflow touches only `*.cs`.

2. http-fetch-a-file-with-an-awkward-name-from-an-agent, `fetch-named.cs`. Accept. Behaviour unchanged: `raw` still appends the name, any other mode calls `build_url`, and only `build` adds `UrlEncode`. Each path prints the same status or failure line, followed by `tool error: yes` when `IsError` is set, in the same order as before. The exit code is the same. The tool names (`start_server`, `build_url`, `transfer`), the argument and field names, `#:package` and the comments recipe.adoc relies on are unchanged. One nit, left as is: `shouldAppendRawName` does not change between iterations but is computed inside the loop. Hoisting it would read slightly better.

3. http-fetch-a-file-with-an-awkward-name-in-csharp, `fetch-named.cs`. Accept. The `(int)` cast on `response.StatusCode` was dropped from the printed line and the comparison. This is safe because `StatusCode` is an `int`: the sibling serve-site program compares it with `== 200` and prints it uncast, and the verified cases pass with `200`/`404` in the output. The `(int)failure.Code` cast is kept, so the CurlException line is unchanged. `Uri.EscapeDataString`, `new Uri(serverUrl, fileName).AbsoluteUri`, `CurlClient`, `CurlRequest`, `CurlException.Code` and `SurlServerOptions.Files` are all still named as recipe.adoc says.

4. http-serve-a-small-website-from-an-agent, `serve-site.cs`. Accept. The output lines, the `same bytes` check against the seeded base64, the final `tool error: yes|no` and the exit code are unchanged. Header names are still compared case-insensitively, as recipe.adoc says, and the moved comment says so. One nit, left as is: `FetchAndReportAsync` returns "was this a tool error", which its name does not say. The call site's `wasToolError` makes it clear, so it was not renamed.

5. http-serve-a-small-website-in-csharp, `serve-site.cs`. Accept. The tuple array became `record SiteFile(Path, Bytes, ExpectedContentType)`, declared after the top-level statements. `FirstOrDefault` still yields null for an unknown path, so the `no-index-page` case still prints `WRONG` and exits 1. The body is still read in full before the comparison. The output format (`/{path} {status} {type} {n} bytes ok|WRONG`) is unchanged. `SurlServerOptions.Files`, `ListenUrls`, `SurlServer.StartAsync`, `BoundUrl`, `CurlClient.SendAsync`, `Headers` and `Body` are still used as recipe.adoc describes.

General: no Surl or Curl API name, no `#:package` line and no MSTest usage changed. No recipe.adoc names a local variable that was renamed. The skill is met throughout: the names state domain intent, `var` is used only where `new` shows the type, guard-style early returns replace the old `if`/`else`, LINQ chains put one operation per line, and the remaining comments explain why.
