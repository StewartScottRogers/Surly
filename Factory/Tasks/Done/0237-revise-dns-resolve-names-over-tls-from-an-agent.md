# Revise dns-resolve-names-over-tls-from-an-agent as its review asks
key: revise-dns-resolve-names-over-tls-from-an-agent-2026-12-05
kind: revision
recipe: dns-resolve-names-over-tls-from-an-agent
depends: []
status: done
## Why
The review in 0121-review-dns-resolve-names-over-tls-from-an-agent.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/dns-resolve-names-over-tls-from-an-agent/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0121-review-dns-resolve-names-over-tls-from-an-agent.md's send-back.
- 2026-12-05 12:12 lane-1: started as author
- 2026-12-05 lane-1 (author): finding 1: the one-call `--dns-over-tls` path is now the `solution` case; the dns URL lookup with `--resolve` is its own case `lookup`; Problem, Solution sentence, claims, program header and default branch updated.
- 2026-12-05 lane-1 (author): finding 2: added `resolver-not-in-zone` and `resolver-untrusted` (both curl exit 6); the Discussion gives that as the reason to ask for the answer itself.
- 2026-12-05 lane-1 (author): finding 3: default taken: dropped "alone" instead of adding a `--dns-transport tcp` case, because its exit code could be checked on windows only (56 there) and the finding asks for all three platforms.
- 2026-12-05 lane-1 (author): finding 4: the Discussion says why there is no default certificate (cites surl-readme) and names `--self-signed`; `no-certificate` now matches surl's message naming it; new case `self-signed` shows exit 6 when verifying and success with `--insecure`.
- 2026-12-05 lane-1 (author): `verify.py` with the `.rel/p23` pins on windows: verified, 8 of 8 cases. `build.py --only` exit 0. `lint.py` exit 1 with 1 finding, none in this recipe: surl-count-the-faults-that-fired/recipe.yml:48. Default taken: left alone (an author lane may not edit another recipe); decision-pending, in the Decisions-Inbox.
- 2026-12-05 12:15 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 12:15 lane-1: started as author
- 2026-12-05 12:17 lane-1 (author), second run: the edits for findings 1 to 4 from the first run are still in the working tree; no recipe file edited by hand. `verify.py` (`.rel/p23` pins, windows): verified, exit 0. `build.py --only` exit 0. `lint.py` exit 1, the same single finding in surl-count-the-faults-that-fired/recipe.yml:48 (task 0195), none in this recipe. Default taken: left alone (an author lane may not edit another recipe); decision-pending, in the Decisions-Inbox. The runner's lint gate is expected to fail again until that string is fixed.
- 2026-12-05 12:17 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 12:17 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-06 01:24 lane-2: started as author
- 2026-12-06 lane-2 (author): findings 1 to 4 were already applied in the committed recipe (see the 2026-12-05 entries); no recipe file edited this run. `lint.py <key>` 0 findings; `verify.py` with the `.rel/p26` pins (Curl v0.4.0-preview.11, Surl v0.1.16) on windows: verified, 8 of 8 cases; `build.py --only` exit 0. No defaults taken. The fresh review is the runner's.
- 2026-12-06 01:26 lane-2: verify dns-resolve-names-over-tls-from-an-agent: exit 0: dns-resolve-names-over-tls-from-an-agent: verified
- 2026-12-06 01:26 lane-2: review of dns-resolve-names-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-06 01:27 lane-2: review of dns-resolve-names-over-tls-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-06 01:27 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:27 lane-2: verify dns-resolve-names-over-tls-from-an-agent: exit 0: dns-resolve-names-over-tls-from-an-agent: verified
- 2026-12-06 01:27 lane-2: gates passed; done
