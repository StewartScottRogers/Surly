<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-see-exactly-what-an-app-sent-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, read-dialogue.cs and verified.yml, with `verify.py` run before and after the fixes on the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0, dotnet 11.0.100), 2026-12-04, windows: 6 of 6 cases pass; `lint.py` after the fixes: 0 findings.

## Findings
1. Fixed. The Discussion said `surl-mcp` has neither a log nor a trace. The `surl-mcp` 0.1.16 README lists `--log-level` and says log lines go to standard error. The sentence now says only that the console `surl`'s trace shows the login answer as `****` and `get_exchanges` does not.
2. Fixed. "The user name and a digest" is not asserted by `before-the-envelope`, which checks the base64 shape. It is now stated as a property of the mechanism and cites `rfc2195`, added to `references` in recipe.yml and to See Also.
3. Fixed. "Each `RCPT TO` answered `250` is a mailbox the message was delivered to" now holds only once the data is answered `250`.
4. Fixed. The envelope sentence cited only `rfc5322`; `rfc5321` added.
5. Fixed. The Discussion did not say what the program's exit codes `1` and `0` mean. One sentence added; the cases `solution` and `fixed` assert them.
6. Fixed. Spelled out on first use: Model Context Protocol (MCP), Uniform Resource Locator (URL), JavaScript Object Notation (JSON), Challenge-Response Authentication Mechanism with Message Digest 5 (CRAM-MD5). The two hosts are now named before "both hosts" is used, and the listen URL is said to be a free loopback port.
7. Not fixed, minor. `Dialogue()` in read-dialogue.cs splits each chunk into lines on its own. If a line were ever recorded across two chunks, it would print as two lines and `solution` would fail. It did not happen in these runs, on windows only. Joining consecutive chunks of one direction before splitting would remove the dependence; the author may do that at the next revision.

No case was added or changed.
