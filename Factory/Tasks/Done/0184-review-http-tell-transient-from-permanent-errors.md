# Review http-tell-transient-from-permanent-errors
key: review-http-tell-transient-from-permanent-errors
kind: review
recipe: http-tell-transient-from-permanent-errors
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
- 2026-12-05 11:16 lane-1: failed: gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:134: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ftp-retry-after-a-refused-login/recipe.yml:142: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:16 lane-1: started as reviewer
- 2026-12-05 11:16 lane-1: verify http-tell-transient-from-permanent-errors: exit 0: http-tell-transient-from-permanent-errors: verified
- 2026-12-05 11:17 lane-1: review of http-tell-transient-from-permanent-errors: a separate reviewer run started
- 2026-12-05 11:18 lane-1: review of http-tell-transient-from-permanent-errors: the reviewer run ended after 1 min, exit 0
- 2026-12-05 11:18 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 11:18 lane-1: verify http-tell-transient-from-permanent-errors: exit 0: http-tell-transient-from-permanent-errors: verified
- 2026-12-05 11:18 lane-1: gates passed; done
