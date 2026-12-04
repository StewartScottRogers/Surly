<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-diagnose-a-refused-login-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, diagnose-login.cs and verified.yml, with `verify.py` on the .rel/p23 pins (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0) on windows, 2026-12-04: 5 of 5 cases passed as received, 6 of 6 after the fixes; `lint.py` 0 findings. `build.py` was not run, so the rendered page was not checked.

## Findings
1. Fixed, missing case added (rubric 4): the Discussion said the record keeps `PASS` with the password as sent, and advised changing a password on that ground, but no case proved it; a printed length of 6 does not. Added case `record-keeps-password` (argument `record`). It passes. The existing cases are unchanged.
2. Fixed, program changed to support that case: `diagnose-login.cs` has one new line in its header comment and, for `record` only, prints whether the `PASS` line equals `PASS s3cret`. The output of the other five arguments is unchanged.
3. Fixed (rubric 8 and 9): the Solution said "both hosts" without naming them. It now reads "two Model Context Protocol (MCP) hosts, `surl-mcp` and `curl-mcp`".
4. Fixed (rubric 9): JSON is now spelled out as JavaScript Object Notation on first use.
5. Not fixed, for a later revision (rubric 5): the program prints "wrong password" for any `login_judged` event with `is_accepted` false. The cases cover only the account `app`; no case shows what an unknown account name gets. The recipe's claims stay within `app`, so this does not block acceptance.
