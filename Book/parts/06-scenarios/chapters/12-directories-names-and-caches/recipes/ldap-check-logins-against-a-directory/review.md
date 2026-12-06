<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ldap-check-logins-against-a-directory
Verdict: accept with fixes
Checked against Book/REVIEW.md, reading recipe.yml, recipe.adoc and verified.yml (status verified, 9 of 9 cases pass, surl 0.1.16, curl 8.23.0, windows only, 2026-12-06); verify.py not re-run.

## Findings

1. Fitness: the Solution (log in to the web server as a directory-only user and get the report) solves the stated Problem; title and first sentence would be found by a search for LDAP-backed logins. `ops` is explained as not needed, so it is not there only to pass the test. No change.
2. Truth, fixed: the Discussion said "`ldap://` is always upgraded before a password is sent ... there is no setting that skips that check". No case proves "always" or "no setting". Replaced with what the test shows: the certificate named by `ca-file` is trusted and names `127.0.0.1`.
3. Truth, fixed: "reading the password from the file's first line" has no case (svc.pass has one line). Now "from a file".
4. Truth, fixed: "so a test can log in even when the directory is down" has no case. Now says only that `ops` logs in with no entry in the directory, which `own-account` proves.
5. Reader, fixed: HTTP, HTTPS, URL and StartTLS were not spelled out on first use; now are. (LDAP was already.)
6. Machine, note, not changed: `--allow-plaintext-auth` appears in the Discussion and the refusal case but not in `surl-options`; the recipe never runs with it, so this is consistent.
7. Note, not changed: verified on windows only; Linux and macOS are for CI. The earlier review's cosmetic IOException note (surl client drops the connection without unbind) is not in the Discussion and need not be.

No cases were changed or added.
