# Review stomps-log-in-over-tls-in-csharp
key: review-stomps-log-in-over-tls-in-csharp
kind: review
recipe: stomps-log-in-over-tls-in-csharp
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: draft (written and self-checked by the recipe writer; not yet independently reviewed)`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `draft (written and self-checked by the recipe writer; not yet independently reviewed)`.
- 2026-12-05 10:17 lane-1: started as reviewer
- 2026-12-05 10:17 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/rediss-log-in-over-tls/recipe.yml:115: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 10:17 lane-1: started as reviewer
- 2026-12-05 10:18 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/rediss-log-in-over-tls/recipe.yml:115: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 10:18 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 18:08 lane-1: started as reviewer
- 2026-12-05 18:08 lane-1: verify stomps-log-in-over-tls-in-csharp: exit 0: stomps-log-in-over-tls-in-csharp: verified
- 2026-12-05 18:08 lane-1: review of stomps-log-in-over-tls-in-csharp: a separate reviewer run started
- 2026-12-05 18:11 lane-1: review of stomps-log-in-over-tls-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-05 18:11 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 18:11 lane-1: verify stomps-log-in-over-tls-in-csharp: exit 0: stomps-log-in-over-tls-in-csharp: verified
- 2026-12-05 18:11 lane-1: gates passed; done
