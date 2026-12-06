# Revise dns-resolve-names-over-tls as its review asks
key: revise-dns-resolve-names-over-tls-2026-12-05
kind: revision
recipe: dns-resolve-names-over-tls
depends: []
status: done
## Why
The review in 0120-review-dns-resolve-names-over-tls.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/dns-resolve-names-over-tls/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0120-review-dns-resolve-names-over-tls.md's send-back.
- 2026-12-05 12:08 lane-1: started as author
- 2026-12-05 lane-1 (author): all four findings met. (1) The one-call `--dns-over-tls` command is now the solution case and Solution block; call-by-name.sh and its script cases are removed, `--resolve` dropped from curl-options, and answer inspection stays in the Discussion through the-answer and nxdomain. Case dns-over-tls-resolver became the solution. (2) Cases name-not-in-zone (now through the resolver, exit 6) and resolver-untrusted-certificate (exit 6) added; the Discussion says both give the same code. (3) "alone" dropped, so no exit-56 case: its code could only be checked on windows here. (4) The Discussion says this recipe serves its zone over DoT and points to dns-look-up-a-name for plain queries.
- 2026-12-05 lane-1: verify.py dns-resolve-names-over-tls: verified, 8 of 8 on windows (surl 0.1.16, curl 8.22.0, .rel/p23); the changed cases are not yet run on linux or macos. build.py --only clean. lint.py: 1 finding, in another recipe (surl-count-the-faults-that-fired/recipe.yml:48), left alone. No policy default needed, nothing added to the Decisions-Inbox; editorial log left alone (outside the author lane); review.md left for the review lane.
- 2026-12-05 12:10 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 12:10 lane-1: started as author
- 2026-12-05 lane-1 (author, second run): the four findings are still applied. verify.py dns-resolve-names-over-tls: verified (windows). build.py --only dns-resolve-names-over-tls: exit 0. lint.py: exit 1 on the same single finding, surl-count-the-faults-that-fired/recipe.yml:48, an uncommitted edit in the recipe of task 0195 (still in Doing); none in this recipe. Not fixed: Lanes.md bars an author from any other recipe. default taken: most reasonable reading (leave the other recipe, report it); decision-pending, appended to Factory/Decisions-Inbox.md.
- 2026-12-05 12:12 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 12:12 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-06 01:22 lane-1: started as author
- 2026-12-06 lane-1 (author, third run): the four findings were already applied in the committed recipe; re-checked, no edit needed. lint.py dns-resolve-names-over-tls: 0 findings. verify.py: verified (windows). build.py --only: clean. No default taken. review.md left for the review lane.
- 2026-12-06 01:23 lane-1: verify dns-resolve-names-over-tls: exit 0: dns-resolve-names-over-tls: verified
- 2026-12-06 01:23 lane-1: review of dns-resolve-names-over-tls: a separate reviewer run started
- 2026-12-06 01:24 lane-1: review of dns-resolve-names-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-06 01:24 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:24 lane-1: verify dns-resolve-names-over-tls: exit 0: dns-resolve-names-over-tls: verified
- 2026-12-06 01:24 lane-1: gates passed; done
