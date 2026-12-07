<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-10-running-in-ci-and-scripts

Verdict: accept with fixes

All 14 programs were read against their pre-reflow text (`git diff`). In every one the order of output lines, their text, the exit codes and the Surl and Curl calls are the same as before. The `#:package` lines, the MCP tool names and argument keys, the Surl.Api and Curl.Api member names, and the absence of any test framework (none of these programs used MSTest) are unchanged. Every `verified.yml` in the chapter reads `verified` for 2026-12-07. Each recipe.adoc still names identifiers that exist in its program, apart from the two fixed below.

1. **Fix.** surl-repeat-a-failure-with-a-fixed-seed-in-csharp, `rerun.cs`: the author renamed the parameter of `PrintWhatTheServerStored` to `endpointServer`, but recipe.adoc line 24 names the call as `server.Files.ReadAsync`. The parameter is now `server` again, so the program reads `server.Files.ReadAsync` as the prose says. Re-verified: `verified`.
2. **Fix.** surl-run-a-test-server-in-ci-in-csharp, `run-in-ci.cs`: the author renamed the parameter of `ReadInbox` to `mailServer`, but recipe.adoc line 22 names the call as `server.Mail.ListMessagesAsync`. The parameter is now `server`, which matches the prose. Re-verified: `verified`.
3. **Checked, no change.** The agent recipes (`*-from-an-agent`, curl-build-test-urls-safely, curl-check-what-a-build-supports): each pair of `McpClient.CreateAsync` blocks became one `StartHost` helper with the same command and the same root variable. The rewritten logic matches the original:
   - `CountUnfinishedExchanges` in keep-logs gives the same sum as the old started minus ended count.
   - `firstFailure?.ExitCode ?? 0` in workers returns 0 when nothing failed, as the old default tuple did.
   - `args is ["info", ..]` in log-to-test-output tests the same condition as the old length-and-first-argument check.
4. **Checked, no change.** surl-smoke-test-every-listener-in-csharp, `smoke.cs`: in the hung case, the `await using` block became an `await using` declaration inside `SmokeWithAHungListener`. The hung server is still disposed after `Smoke` returns. The exchanges line still prints only in the default mode.
5. **Nit, left as is.** curl-check-what-a-build-supports, `run-what-it-can.cs`: `foreach (var test in tests)` keeps `var` over a seven-field tuple whose type is not visible on the line. Skill rule 2 prefers an explicit type, but writing out the tuple type would make the line harder to read, so the `var` stays.
