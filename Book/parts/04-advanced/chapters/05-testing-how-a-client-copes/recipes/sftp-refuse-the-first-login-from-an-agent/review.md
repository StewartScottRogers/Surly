<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sftp-refuse-the-first-login-from-an-agent
Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `refuse-first-login.cs`, `mcp.json`, the generated blocks, `verified.yml`, and a fresh `verify.py` run with the pinned release programs in `.rel/p23` (surl-mcp 0.1.16, curl-mcp from Curl v0.4.0-preview.8) on Windows on 2026-12-04: the recipe is `verified`, with all four cases passing. Linux and macOS were not run.

## Findings

1. Fixed: the Discussion said the rule refuses a login "whatever its password for the first two attempts it judges", which reads against its own later statement, shown by `wrong-password`, that a wrong password is refused by the account check and uses none of the rule. It now says the rule refuses a login, even one with the right password, for the first two attempts that reach it.
2. Fixed: `-s`, `-S` and the count in `--retry 1` were used and not explained. The Discussion now says what each does here.
3. Fixed: "URLs" is now spelled out as Uniform Resource Locators on first use.
4. Noted, not changed: no case isolates the confinement by `SURL_MCP_ROOT` and `CURL_MCP_ROOT` or times the one-second wait of `--retry-delay 1`. Both sentences only say what the setting is for.

No cases were added or changed.
