# Revise http-check-logins-against-ldap as its review asks
key: revise-http-check-logins-against-ldap-2026-12-04
kind: revision
recipe: http-check-logins-against-ldap
depends: []
status: done
## Why
The review in 0074-review-http-check-logins-against-ldap.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/03-secure-servers/chapters/06-managing-accounts/recipes/http-check-logins-against-ldap/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-04 runner: written from 0074-review-http-check-logins-against-ldap.md's send-back.
- 2026-12-04 14:03 lane-1: started as author
- 2026-12-04 lane-1 (author): finding 1 satisfied inside the recipe folder. The solution case now first reads the directory's entries (GET /v1/directory on its control endpoint, {{port3}}) and then, after --next, logs alice in to the web server. Because the command names a directory port, the generator now starts the directory before the web server in the Solution block, run.sh and run.ps1. Expected stdout is the exact LDIF and report. Discussion updated to match. Findings 2 to 8 needed nothing from the author (2 to 6 were fixed by the reviewer; `ops` is kept on the web server).
- 2026-12-04 lane-1 (author): run on Windows with the .rel/p23 pins: lint 0 findings, verify http-check-logins-against-ldap verified (10 cases), build --only succeeded. run.sh (pinned surl and curl) and run.ps1 (pinned surl, the system curl.exe), each in a scratch directory, printed `q3 total: 1200`; for run.sh under Git Bash, MSYS2_ARG_CONV_EXCL=/CN= was set for openssl. Linux and macOS not run.
- 2026-12-04 lane-1 (author): default taken: "A decision not listed here is taken on the most reasonable reading": fix the recipe rather than wait for the generator change the review prefers, since an author lane may not change Book/build/ (Lanes.md). A `curl` read over ldap:// was tried first and dropped: the pinned Windows curl answered exit 38 without a login and exit 4 (explicit TLS not supported) with --ssl-reqd. decision-pending; the generator change and the sibling recipe are in Decisions-Inbox.md.
- 2026-12-04 14:07 lane-1: verify http-check-logins-against-ldap: exit 0: http-check-logins-against-ldap: verified
- 2026-12-04 14:07 lane-1: review of http-check-logins-against-ldap: a separate reviewer run started
- 2026-12-04 14:08 lane-1: review of http-check-logins-against-ldap: the reviewer run ended after 2 min, exit 0
- 2026-12-04 14:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-04 14:09 lane-1: verify http-check-logins-against-ldap: exit 0: http-check-logins-against-ldap: verified
- 2026-12-04 14:09 lane-1: gates passed; done
