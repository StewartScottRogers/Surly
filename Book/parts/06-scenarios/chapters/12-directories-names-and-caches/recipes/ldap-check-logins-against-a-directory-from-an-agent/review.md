<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ldap-check-logins-against-a-directory-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, using recipe.yml, recipe.adoc, program.cs, and verified.yml (status verified 2026-12-06 on windows: surl-mcp 0.1.16, curl-mcp 0.4.0.0, 3 of 3 cases pass). I did not re-run verify.py; the prose edits below touch no case, and the bibliography holds all five cited keys.
1. Fitness (1-3): the Solution does what the Problem asks, with no unneeded option. `-S` and `--max-time` are ordinary hygiene and are explained. Accepted.
2. Truth (4-5), fixed: the Discussion claimed the bind runs "over a connection upgraded with StartTLS" and that `ops` is "judged without the directory", and that a directory-only web server "asks a login too". No case shows any of these. I reworded: the directory is started so it can offer StartTLS, the test does not show whether the bind was upgraded, `ops` is not used by these cases, and the console recipe is a pointer only.
3. Truth (4), fixed: "this directory checks a bind against its accounts, not against a password in an entry" had no case. Replaced with what program.cs shows: the seeded entries carry no password, so `-u` supplies the accounts.
4. Truth (7), fixed minimally: the Discussion was silent on why a refusal is 401. I added one sentence restating the `refused` case (neither the web server's account list nor the directory accepts the login) and that the cases show no loosening option. The author may want a case on `--user-ldap` and an anonymous request if a loosening option exists.
5. Reader (9), fixed: spelled out HTTP, URLs, TLS, HTTPS and JSON at first use. LDAP and LDIF were already spelled out.
6. Voice (10): no exclamation marks, "simply" or "just". Accepted.
7. Machine (11-12): the three case ids and claims are specific (counts, statuses, event order). A port could implement from them. Accepted.
8. Missing case, not added: a login as `ops` against the web server's own account list would prove the claim I removed. Left for the author.
