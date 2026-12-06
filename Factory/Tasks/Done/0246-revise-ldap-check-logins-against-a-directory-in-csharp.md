# Revise ldap-check-logins-against-a-directory-in-csharp as its review asks
key: revise-ldap-check-logins-against-a-directory-in-csharp-2026-12-06
kind: revision
recipe: ldap-check-logins-against-a-directory-in-csharp
depends: []
status: done
## Why
The review in 0216-review-ldap-check-logins-against-a-directory-in-csharp.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/06-scenarios/chapters/12-directories-names-and-caches/recipes/ldap-check-logins-against-a-directory-in-csharp/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-06 runner: written from 0216-review-ldap-check-logins-against-a-directory-in-csharp.md's send-back.
- 2026-12-06 01:58 lane-1: started as author
- 2026-12-06 lane-1 author: applied findings 3-6. Cut the StartTLS, first-line, "not a password in an entry" (softened to what the seeded run shows), `ops`-without-directory and Timeout-bounds claims (Timeout kept, described as a setting). Added the refusal reasoning limited to what the cases show. Split `refused` into wrong-password, unknown-login, no-login (program.cs args and recipe.yml). Said the 10-second wait is a harness concession. lint 0 findings; verify.py: verified (windows); build --only clean. Defaults taken: none. Finding 7 needs no action. Fresh review is the runner's.
- 2026-12-06 02:00 lane-1: verify ldap-check-logins-against-a-directory-in-csharp: exit 0: ldap-check-logins-against-a-directory-in-csharp: verified
- 2026-12-06 02:00 lane-1: review of ldap-check-logins-against-a-directory-in-csharp: a separate reviewer run started
- 2026-12-06 02:01 lane-1: review of ldap-check-logins-against-a-directory-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-06 02:01 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 02:01 lane-1: verify ldap-check-logins-against-a-directory-in-csharp: exit 0: ldap-check-logins-against-a-directory-in-csharp: verified
- 2026-12-06 02:01 lane-1: gates passed; done
