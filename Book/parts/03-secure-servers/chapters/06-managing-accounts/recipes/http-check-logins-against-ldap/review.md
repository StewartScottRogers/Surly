<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-check-logins-against-ldap
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, verified.yml, the generated blocks, run.sh and run.ps1, with the pins in .rel/p23 (surl 0.1.16; Curl port reporting curl 8.22.0) on Windows, 2026-12-04: lint 0 findings, verify verified (10 cases). run.sh and run.ps1, each copied alone into a scratch directory, started both servers and printed the directory's entries and `q3 total: 1200` (run.sh under Git Bash with `MSYS2_ARG_CONV_EXCL=/CN=` for openssl). Linux and macOS not run.

## Findings

The earlier review's blocking finding is satisfied: the Solution block, run.sh and run.ps1 now start the directory before the web server, and the Solution solves the Problem.

### Minor fixes made here (recipe.adoc only; no case added or changed)

1. Rubric 5: the Discussion said the password in `bind-password-file` is "never on a command line", but the directory's own command has `-u svc:svcpass`. It now says it is not on the web server's command line.
2. Rubric 6: `-v` and `--log-file ldap.log` on the directory were not named. The sentence about `ldap.log` now names them.
3. Rubric 4: the statement that `--next` keeps the control token from the web server has no case. It now cites the curl manual.
4. Exit codes were not explained. Added one sentence: `curl` exits 0 on a `401` without `-f`, so the status is what to read (the refusal cases expect exit 0 and `401`; curl manual).

### Notes, no change

5. Rubric 3: the directory read in the Solution is more than the Problem asks. It is also what makes the generator print the directory server. The question of changing `solution_servers` in `Book/build/recipes.py` is in `Factory/Decisions-Inbox.md` (0232); if it is changed, the author can decide whether the read stays.
6. The sibling `ldap-check-logins-against-a-directory` has a generated Solution that starts only the web server (seen in its `.generated/solution.adoc`). It is outside this review; the inbox entry above names it.
7. "A `surl` whose only accounts are in the directory asks a login too" has no case here. It is cross-referenced to `ldap-check-logins-against-a-directory`, which has that case.
