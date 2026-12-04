# Review ftp-give-a-group-write-access-from-an-agent
key: review-ftp-give-a-group-write-access-from-an-agent
kind: review
recipe: ftp-give-a-group-write-access-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 16:17 lane-1: started as reviewer
- 2026-12-03 16:17 lane-1: verify ftp-give-a-group-write-access-from-an-agent: exit 0: ftp-give-a-group-write-access-from-an-agent: verified
- 2026-12-03 16:17 lane-1: review of ftp-give-a-group-write-access-from-an-agent: a separate reviewer run started
- 2026-12-03 16:21 lane-1: review of ftp-give-a-group-write-access-from-an-agent: the reviewer run ended after 4 min, exit 0
- 2026-12-03 16:21 lane-1: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, recipe.adoc, recipe.yml, who-may-write.cs; lint, verify and build again
- 2026-12-03 16:22 lane-1: verify ftp-give-a-group-write-access-from-an-agent: exit 0: ftp-give-a-group-write-access-from-an-agent: verified
- 2026-12-03 16:22 lane-1: gates passed; done
