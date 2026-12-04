<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-until-the-server-is-up-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, wait-for-server.cs and verified.yml, with lint.py (0 findings) and verify.py run on 2026-12-03 on windows against surl-mcp 0.1.16 (release v0.1.16), curl-mcp 0.4.0.0 (release v0.4.0-preview.8), dotnet 11.0.100, ModelContextProtocol.Core 2.4.0: 3 of 3 cases passed as found, 4 of 4 after the fixes.

## Findings
1. Fixed, and a case added: the Discussion's claim that `--retry 5` alone does not retry a refused connection had a citation of the upstream manual but no case against this project's `curl`. Added case `curl-retry-alone` (`--retry 5 --retry-delay 1`, no server: exit code 7, 0 retries). It passes. The three existing cases are unchanged.
2. Fixed: to run that case, `wait-for-server.cs` gained an `alone` scenario and its header comment line. The `curl` tool call and the reading of its answer moved into a `RunCurl` function that the `curl` and `alone` scenarios share. The output of the `curl` scenario is unchanged and its case still passes.
3. Fixed: the Discussion sentence on `--retry 5` alone now says what the new case observes (exit code `7`, no retries) instead of "would not retry".
4. Fixed: Uniform Resource Locator (URL) is now spelled out on its first use in the Discussion.
5. Left as it is: the confinement by `SURL_MCP_ROOT` and `CURL_MCP_ROOT`, and the `curl` tool running "in-process", describe how the hosts are set up; no case tests either.
6. Left as it is: `mcp.json` configures the same two hosts and root variables, but starts them through `dnx` at pinned versions, while the program starts them by name from PATH. "The same configuration" is close enough for a reader.
7. Left as it is: the one-second pause between transfers in `gives-up`, and the program ending on a failure other than `7`, are visible in the program shown but are not asserted by a case (the case checks output and exit code, not timing).
