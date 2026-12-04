<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-check-logins-against-ldap-in-csharp
Verdict: accept with fixes
Checked against REVIEW.md with Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8 and dotnet 11.0.100 (pin set .rel/p23) on windows, 2026-12-04: the 6 original cases passed; after the changes below, lint reports 0 findings, 8 of 8 cases pass and the book builds. Probes outside the recipe: without `ca-file`, or with a directory that has no certificate, alice is refused 401; with no local accounts on the web server, a request with no login is still 401 and alice is served.

## Findings

1. Added case, `entry-password` (Truth, 4). The Discussion said the directory does not check a bind against a password in an entry, but no case put a password in an entry: carol's entry in `starter` has none. The new case adds carol with `userPassword` and no directory account, and she is refused 401. Added the matching `entry-password` branch to `ldap-logins.cs` and one sentence to the Discussion.
2. Added case, `own-account` (Truth, 4 and 5). "`ops` is judged without the directory" had no case, and the `local-shadows` claim "never asked of the directory" rested on a 401 alone. The new case refuses bob's directory password, serves ops, and counts 0 judged logins on the directory. Added the `own` branch to `ldap-logins.cs`, set `RecordExchanges = true` on the directory, and updated the Discussion. The six earlier cases are unchanged.
3. Fixed (Fitness, 3). The comment in `ldap-logins.cs` said `ops` is there "so every request needs a login", which the Discussion contradicts and the probe disproves. Removed that clause. The Discussion now says `ops` is not what makes the server ask for a login, and points to `ldap-check-logins-against-a-directory`, which has the case.
4. Fixed (Truth, 4). "A `uid=` entry for each person" followed a list that included `svc`, which has an account and no entry. The sentence now says `svc` is an account only.
5. Fixed (Reader, 9). "URL" is now spelled out on first use.
6. Fixed (Truth, 5). "The one HTTP login that carries the password itself" claimed more than the recipe shows. It now says HTTP Basic "carries the password itself".
7. Fixed (references). LDIF now cites `rfc2849`, added to the Discussion, See Also and `references` in `recipe.yml`.
8. Noted, not changed (Truth, 4). The statement that `CertificateFile` and `KeyFile` let the directory upgrade with StartTLS has no case here that shows the upgrade. The probe agrees that the login fails without a certificate on the directory, and the console recipes check the upgrade in the directory's log.
