# Review ftp-retry-after-a-refused-login
key: review-ftp-retry-after-a-refused-login
kind: review
recipe: ftp-retry-after-a-refused-login
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 11:10 lane-2: started as reviewer
- 2026-12-05 11:10 lane-2: verify ftp-retry-after-a-refused-login: exit 0: ftp-retry-after-a-refused-login: verified
- 2026-12-05 11:10 lane-2: review of ftp-retry-after-a-refused-login: a separate reviewer run started
- 2026-12-05 11:25 lane-2: review of ftp-retry-after-a-refused-login: the reviewer run ended after 15 min, exit 0
- 2026-12-05 11:25 lane-2: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-05 11:25 lane-2: failed (book-wide lint, not counted): gate after_review: after the review, python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/http-tell-transient-from-permanent-errors-from-an-agent/recipe.yml:113: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/http-tell-transient-from-permanent-errors-from-an-agent/recipe.yml:122: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:25 lane-1: started as reviewer
- 2026-12-05 11:25 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/http-tell-transient-from-permanent-errors-from-an-agent/recipe.yml:113: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/http-tell-transient-from-permanent-errors-from-an-agent/recipe.yml:122: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:25 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 22:15 lane-1: started as reviewer
- 2026-12-05 22:16 lane-1: verify ftp-retry-after-a-refused-login: exit 0: ftp-retry-after-a-refused-login: verified
- 2026-12-05 22:16 lane-1: review of ftp-retry-after-a-refused-login: a separate reviewer run started
- 2026-12-05 22:19 lane-1: review of ftp-retry-after-a-refused-login: the reviewer run ended after 3 min, exit 0
- 2026-12-05 22:19 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 22:19 lane-1: verify ftp-retry-after-a-refused-login: exit 0: ftp-retry-after-a-refused-login: verified
- 2026-12-05 22:19 lane-1: gates passed; done
