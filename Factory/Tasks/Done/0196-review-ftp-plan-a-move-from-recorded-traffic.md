# Review ftp-plan-a-move-from-recorded-traffic
key: review-ftp-plan-a-move-from-recorded-traffic
kind: review
recipe: ftp-plan-a-move-from-recorded-traffic
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 11:41 lane-1: started as reviewer
- 2026-12-05 11:42 lane-1: verify ftp-plan-a-move-from-recorded-traffic: exit 0: ftp-plan-a-move-from-recorded-traffic: verified
- 2026-12-05 11:42 lane-1: review of ftp-plan-a-move-from-recorded-traffic: a separate reviewer run started
- 2026-12-05 11:46 lane-1: review of ftp-plan-a-move-from-recorded-traffic: the reviewer run ended after 4 min, exit 0
- 2026-12-05 11:46 lane-1: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, plan-move.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-05 11:46 lane-1: failed (book-wide lint, not counted): gate after_review: after the review, python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 11:46 lane-1: started as reviewer
- 2026-12-05 11:46 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 11:46 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 23:33 lane-2: started as reviewer
- 2026-12-05 23:34 lane-2: verify ftp-plan-a-move-from-recorded-traffic: exit 0: ftp-plan-a-move-from-recorded-traffic: verified
- 2026-12-05 23:34 lane-2: review of ftp-plan-a-move-from-recorded-traffic: a separate reviewer run started
- 2026-12-05 23:36 lane-2: review of ftp-plan-a-move-from-recorded-traffic: the reviewer run ended after 3 min, exit 0
- 2026-12-05 23:36 lane-2: gates passed; done
