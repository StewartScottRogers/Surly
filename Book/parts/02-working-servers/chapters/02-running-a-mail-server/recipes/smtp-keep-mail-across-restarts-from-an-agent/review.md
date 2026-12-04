<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-keep-mail-across-restarts-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, keep-mail.cs and verified.yml, with lint.py, verify.py and build.py run on the pinned releases in .rel/p23 (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8) on windows, 2026-12-03: 9 of 9 cases pass.

## Findings

1. Fixed, case added (`uidvalidity-kept`). The Discussion said a client that remembers unique identifiers (UIDs) need not start over, but no case checked `UIDVALIDITY`, and without it a remembered UID means nothing. The new case shows it unchanged across the restart, with next UID 2. The Discussion now says so.
2. Fixed, case added (`directory-refused`). "It must exist and sit inside the folder `surl-mcp` is confined to" had no case. The new case shows both refusals. The Discussion now says why an outside folder is refused, that `SURL_MCP_ROOT` is what widens it, and that a missing folder is `exit_code` 37.
3. Fixed. Removed claims with no case: the `{"timed_out":true}` answer, "releases its ports", and `standardError` in the `curl` tool's answer.
4. Fixed. Spelled out on first use: Model Context Protocol (MCP), Uniform Resource Locator (URL), Simple Mail Transfer Protocol (SMTP), JavaScript Object Notation (JSON); moved the Internet Message Access Protocol (IMAP) expansion to its first use.
5. Fixed. Added that the listen URLs ask for port `0`, so `bound_urls` is read again after each start; added why a folder belongs to one server; reworded why the program does not print the in-use message.
6. Minor edits that go with findings 1 and 2: `keep-mail.cs` gained the `validity` and `refused` branches, two helpers, their header lines and one `using`; `recipe.yml` gained `-X` in `curl-options` and 37 and 124 in `exit-codes`. The seven earlier cases are unchanged.
7. Left as it is, since a reviewer does not change cases: the `on-disk` claim ends "the stale lock is no obstacle to a restart", but that case does not restart. `solution` and `second-restart` restart over the same lock file, so the statement is tested, by other cases.
