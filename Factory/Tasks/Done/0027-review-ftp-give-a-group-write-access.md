# Review ftp-give-a-group-write-access
key: review-ftp-give-a-group-write-access
kind: review
recipe: ftp-give-a-group-write-access
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 16:01 lane-1: started as reviewer
- 2026-12-03 16:02 lane-1: verify ftp-give-a-group-write-access: exit 0: ftp-give-a-group-write-access: verified
- 2026-12-03 16:02 lane-1: review of ftp-give-a-group-write-access: a separate reviewer run started
- 2026-12-03 16:16 lane-1: review of ftp-give-a-group-write-access: the reviewer run ended after 14 min, exit 0
- 2026-12-03 16:16 lane-1: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, recipe.adoc, recipe.yml, run.ps1, run.sh, spare/plan.txt; lint, verify and build again
- 2026-12-03 16:17 lane-1: verify ftp-give-a-group-write-access: exit 0: ftp-give-a-group-write-access: verified
- 2026-12-03 16:17 lane-1: gates passed; done
