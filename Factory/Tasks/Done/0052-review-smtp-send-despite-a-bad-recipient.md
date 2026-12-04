# Review smtp-send-despite-a-bad-recipient
key: review-smtp-send-despite-a-bad-recipient
kind: review
recipe: smtp-send-despite-a-bad-recipient
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 22:31 lane-1: started as reviewer
- 2026-12-03 22:31 lane-1: verify smtp-send-despite-a-bad-recipient: exit 0: smtp-send-despite-a-bad-recipient: verified
- 2026-12-03 22:31 lane-1: review of smtp-send-despite-a-bad-recipient: a separate reviewer run started
- 2026-12-03 22:36 lane-1: review of smtp-send-despite-a-bad-recipient: the reviewer run ended after 5 min, exit 0
- 2026-12-03 22:36 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 22:36 lane-1: verify smtp-send-despite-a-bad-recipient: exit 0: smtp-send-despite-a-bad-recipient: verified
- 2026-12-03 22:36 lane-1: gates passed; done
