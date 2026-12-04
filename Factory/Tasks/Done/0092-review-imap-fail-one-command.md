# Review imap-fail-one-command
key: review-imap-fail-one-command
kind: review
recipe: imap-fail-one-command
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-04 16:12 lane-1: started as reviewer
- 2026-12-04 16:13 lane-1: verify imap-fail-one-command: exit 0: imap-fail-one-command: verified
- 2026-12-04 16:13 lane-1: review of imap-fail-one-command: a separate reviewer run started
- 2026-12-04 16:19 lane-1: review of imap-fail-one-command: the reviewer run ended after 6 min, exit 0
- 2026-12-04 16:19 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-04 16:19 lane-1: verify imap-fail-one-command: exit 0: imap-fail-one-command: verified
- 2026-12-04 16:19 lane-1: gates passed; done
