# Review mqtt-restore-the-bus-between-tests-from-an-agent
key: review-mqtt-restore-the-bus-between-tests-from-an-agent
kind: review
recipe: mqtt-restore-the-bus-between-tests-from-an-agent
depends: []
status: parked
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 09:58 lane-2: started as reviewer
- 2026-12-05 09:58 lane-2: failed: gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/05-one-bus-many-protocols/recipes/kafka-read-records-over-mqtt-from-an-agent/recipe.yml:33: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 09:58 lane-1: started as reviewer
- 2026-12-05 09:58 lane-1: failed: gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/05-one-bus-many-protocols/recipes/kafka-read-records-over-mqtt-from-an-agent/recipe.yml:33: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 09:58 lane-1: parked after 2 failed tries; the next lane takes the next ready task
