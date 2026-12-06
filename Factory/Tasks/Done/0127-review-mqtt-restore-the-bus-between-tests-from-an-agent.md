# Review mqtt-restore-the-bus-between-tests-from-an-agent
key: review-mqtt-restore-the-bus-between-tests-from-an-agent
kind: review
recipe: mqtt-restore-the-bus-between-tests-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 09:58 lane-2: started as reviewer
- 2026-12-05 09:58 lane-2: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/05-one-bus-many-protocols/recipes/kafka-read-records-over-mqtt-from-an-agent/recipe.yml:33: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 09:58 lane-1: started as reviewer
- 2026-12-05 09:58 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/05-one-bus-many-protocols/recipes/kafka-read-records-over-mqtt-from-an-agent/recipe.yml:33: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 09:58 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 16:41 lane-2: started as reviewer
- 2026-12-05 16:42 lane-2: verify mqtt-restore-the-bus-between-tests-from-an-agent: exit 0: mqtt-restore-the-bus-between-tests-from-an-agent: verified
- 2026-12-05 16:42 lane-2: review of mqtt-restore-the-bus-between-tests-from-an-agent: a separate reviewer run started
- 2026-12-05 16:55 lane-2: review of mqtt-restore-the-bus-between-tests-from-an-agent: the reviewer run ended after 13 min, exit 0
- 2026-12-05 16:55 lane-2: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, recipe.adoc, recipe.yml, restore-bus.cs; lint, verify and build again
- 2026-12-05 16:56 lane-2: verify mqtt-restore-the-bus-between-tests-from-an-agent: exit 0: mqtt-restore-the-bus-between-tests-from-an-agent: verified
- 2026-12-05 16:56 lane-2: gates passed; done
