# Review http-tell-a-clean-close-from-a-reset-from-an-agent
key: review-http-tell-a-clean-close-from-a-reset-from-an-agent
kind: review
recipe: http-tell-a-clean-close-from-a-reset-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 11:16 lane-1: started as reviewer
- 2026-12-05 11:16 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:134: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:142: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:16 lane-1: started as reviewer
- 2026-12-05 11:16 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:134: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:142: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:16 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 23:04 lane-1: started as reviewer
- 2026-12-05 23:04 lane-1: verify http-tell-a-clean-close-from-a-reset-from-an-agent: exit 0: http-tell-a-clean-close-from-a-reset-from-an-agent: verified
- 2026-12-05 23:04 lane-1: review of http-tell-a-clean-close-from-a-reset-from-an-agent: a separate reviewer run started
- 2026-12-05 23:07 lane-1: review of http-tell-a-clean-close-from-a-reset-from-an-agent: the reviewer run ended after 3 min, exit 0
- 2026-12-05 23:07 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 23:08 lane-1: verify http-tell-a-clean-close-from-a-reset-from-an-agent: exit 0: http-tell-a-clean-close-from-a-reset-from-an-agent: verified
- 2026-12-05 23:08 lane-1: gates passed; done
