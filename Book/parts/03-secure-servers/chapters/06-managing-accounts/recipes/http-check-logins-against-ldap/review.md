<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-check-logins-against-ldap
Verdict: send back
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, the generated blocks and run.sh, with the pins in .rel/p23 (surl 0.1.16, Surl release v0.1.16; Curl port 0.4.0-preview.8, reporting curl 8.22.0) on Windows, 2026-12-04: lint 0 findings, verify 10 of 10 cases pass (8 as written, 2 added here), build succeeds.

## Findings

1. **Blocking (rubric 1 and 8): the printed Solution does not solve the Problem.** The Solution block, run.sh (and run.ps1, generated from the same server list) start only the web server. The directory on port 8080 is never started. It appears only after the checked claims, under "The claims also use these servers". Running run.sh in a scratch directory (with `MSYS2_ARG_CONV_EXCL=/CN=` for openssl under Git Bash) exits 0 but prints `401 Unauthorized` instead of `q3 total: 1200`, and web.log says `Login refused: password alice (directory: could not connect)`. Starting both servers by hand gives `200` for alice. verify.py does not catch this because it starts every server.
   Cause: `solution_servers` in `Book/build/recipes.py` keeps only servers whose command shares a port placeholder with the solution's command. The solution names `{{port2}}` (web) only, so the directory, which the web server depends on through `{{port}}`, is dropped.
   To satisfy: the Solution block, run.sh and run.ps1 start the directory before the web server. The clean fix is a factory task for the mechanic: have `solution_servers` follow port references from each chosen server to the servers that listen on them. Then rebuild and run run.sh to see `q3 total: 1200`. The sibling `ldap-check-logins-against-a-directory` has a generated Solution with the same omission, so the same task should cover it and any other recipe whose servers depend on each other. Neither the cases nor the prose can fix this within a reviewer's remit.

## Minor fixes made here

2. recipe.yml comment: it said the web server holds `ops` "so that every request needs a login". The prose and the surl manual say a `--user-ldap` directory already counts as a configured account, so the comment now says only that `ops` is judged without the directory. The Discussion now also says that `ops` is not what makes the server ask for a login. (Rubric 3: `ops` could be dropped from the web server, but the `no-login` claim is worded around it, so the author decides.)
3. Added case `own-account` (missing case): `ops:opspass` is served, `200`. The Discussion described `ops` with no case behind it. The sentence now says the directory does not hold it and it logs in.
4. Added case `directory-side` (missing case): ldap.log shows StartTLS accepted, a bind as `svc`, a search under `ou=people` finding one entry, and a bind as `alice`. The search-then-bind and StartTLS statements had no case. One Discussion sentence restates it.
5. Rubric 9: spelled out Uniform Resource Locator (URL) at "LDAP URL".
6. Rubric 6: `--next`, used by `local-shadows`, was not explained. Added a sentence to the Discussion and `--next` to `curl-options`.

## Notes, no change

7. "A `surl` whose only accounts are in the directory asks a login too" has no case in this recipe. It is cited to `ldap-check-logins-against-a-directory`, and the surl manual says the same.
8. The existing eight cases are unchanged.
