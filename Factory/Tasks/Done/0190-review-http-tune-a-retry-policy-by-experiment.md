# Review http-tune-a-retry-policy-by-experiment
key: review-http-tune-a-retry-policy-by-experiment
kind: review
recipe: http-tune-a-retry-policy-by-experiment
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 11:27 lane-2: started as reviewer
- 2026-12-05 11:27 lane-2: failed: gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/http-tell-transient-from-permanent-errors-from-an-agent/recipe.yml:113: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/http-tell-transient-from-permanent-errors-from-an-agent/recipe.yml:122: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 2 finding(s) 
- 2026-12-05 11:27 lane-1: started as reviewer
- 2026-12-05 11:27 lane-1: verify http-tune-a-retry-policy-by-experiment: exit 0: http-tune-a-retry-policy-by-experiment: verified
- 2026-12-05 11:28 lane-1: review of http-tune-a-retry-policy-by-experiment: a separate reviewer run started
- 2026-12-05 11:30 lane-1: review of http-tune-a-retry-policy-by-experiment: the reviewer run ended after 2 min, exit 0
- 2026-12-05 11:30 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 11:30 lane-1: verify http-tune-a-retry-policy-by-experiment: exit 0: http-tune-a-retry-policy-by-experiment: verified
- 2026-12-05 11:30 lane-1: gates passed; done
