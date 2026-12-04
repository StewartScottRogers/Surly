# Review surl-refuse-to-reset-a-real-directory
key: review-surl-refuse-to-reset-a-real-directory
kind: review
recipe: surl-refuse-to-reset-a-real-directory
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 21:21 lane-1: started as reviewer
- 2026-12-03 21:21 lane-1: verify surl-refuse-to-reset-a-real-directory: exit 0: surl-refuse-to-reset-a-real-directory: verified
- 2026-12-03 21:21 lane-1: review of surl-refuse-to-reset-a-real-directory: a separate reviewer run started
- 2026-12-03 21:27 lane-1: review of surl-refuse-to-reset-a-real-directory: the reviewer run ended after 6 min, exit 0
- 2026-12-03 21:27 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 21:28 lane-1: verify surl-refuse-to-reset-a-real-directory: exit 0: surl-refuse-to-reset-a-real-directory: verified
- 2026-12-03 21:28 lane-1: gates passed; done
