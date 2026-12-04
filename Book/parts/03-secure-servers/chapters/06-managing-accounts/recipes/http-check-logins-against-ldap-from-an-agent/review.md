<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-check-logins-against-ldap-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `ldap-logins.cs`, the console recipe `http-check-logins-against-ldap`, `ldap-check-logins-against-a-directory`, and `verify.py` on 2026-12-04 with the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0): 6 of 6 cases pass on windows after the fixes; `lint.py` reports 0 findings. Linux and macOS were not run.

## Findings

1. Fixed, case added: the Discussion said the web server's own account `ops` is judged without the directory, and no case logged in as `ops`. Added the case `own-account` to `recipe.yml` and an `own` branch, with its header comment line, to `ldap-logins.cs`. The five earlier cases are unchanged. The sentence now says what the case shows: the directory does not hold `ops`, and it is served the report.
2. Fixed: the comment in `ldap-logins.cs` said `ops` is there "so every request needs a login", which contradicts the Discussion's statement that a server with only directory accounts asks a login too. The comment now calls `ops` the server's own account.
3. Fixed: Uniform Resource Locator (URL) was not spelled out. It is now, on first use, and the `--user-ldap` sentence was adjusted to fit.
4. Fixed: the sentence on the directory's accounts and entries counted `svc` among the people, and "a `uid=` entry for each person" did not say who has one. It now separates the accounts (`alice`, `bob`, `svc`) from the entries (`alice`, `bob`).
5. Fixed: added the `surl-readme` citation to "all or none" and to the search-then-bind description, neither of which a case here shows on its own.
6. Noted, not changed: "a `surl` whose only accounts are in the directory asks a login too" has no case in this recipe. It is a pointer to `ldap-check-logins-against-a-directory`, whose case `directory-alone-asks-a-login` covers it on the console.
7. Noted, not changed: `verified.yml` lists windows only.
