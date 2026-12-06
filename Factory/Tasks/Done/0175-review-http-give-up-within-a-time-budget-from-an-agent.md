# Review http-give-up-within-a-time-budget-from-an-agent
key: review-http-give-up-within-a-time-budget-from-an-agent
kind: review
recipe: http-give-up-within-a-time-budget-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 11:14 lane-1: started as reviewer
- 2026-12-05 11:14 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:134: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:142: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:14 lane-1: started as reviewer
- 2026-12-05 11:14 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:134: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:142: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:14 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 22:37 lane-2: started as reviewer
- 2026-12-05 22:39 lane-2: verify http-give-up-within-a-time-budget-from-an-agent: exit 0: http-give-up-within-a-time-budget-from-an-agent: verified
- 2026-12-05 22:39 lane-2: review of http-give-up-within-a-time-budget-from-an-agent: a separate reviewer run started
- 2026-12-05 22:43 lane-2: review of http-give-up-within-a-time-budget-from-an-agent: the reviewer run ended after 5 min, exit 0
- 2026-12-05 22:43 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 22:45 lane-2: verify http-give-up-within-a-time-budget-from-an-agent: exit 0: http-give-up-within-a-time-budget-from-an-agent: verified
- 2026-12-05 22:45 lane-2: gates passed; done
