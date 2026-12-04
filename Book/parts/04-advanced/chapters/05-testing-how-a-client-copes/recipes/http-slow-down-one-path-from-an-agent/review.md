<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-slow-down-one-path-from-an-agent
Verdict: accept with fixes
Checked against the rubric in `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `slow-path.cs`, `mcp.json` and `verified.yml`, and a fresh `verify.py` run on 2026-12-04 on Windows with the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0, dotnet 11.0.100): 3 of 3 cases pass; `lint.py` reports 0 findings.

## Findings
1. Fixed: "URL" was not spelled out on first use (rubric 9). It now reads Uniform Resource Locator (URL).
2. Fixed: the Discussion called `mcp.json` "the same configuration" as the program's. The program starts the hosts by name; `mcp.json` starts them through `dnx` at pinned versions. The sentence now says so.
3. Fixed: `listen_urls` and the use of `server_id` were not explained (rubric 6). One sentence and one clause added.
4. Fixed: the Discussion said the rule holds "`/slow` or anything under it", but no case here requests `/slow` itself (rubric 4). It now says "a path under `/slow`". The console recipe `http-slow-down-one-path` has the case for `/slow` itself. No case added: with the program's two fetches both held, their output lines would race.
5. No change: the cases prove the slow call ends with exit code 28 within five seconds, not at exactly two. The Discussion claims no more than that.
6. No change: `verified.yml` records Windows only. Linux and macOS are not covered by this review.
