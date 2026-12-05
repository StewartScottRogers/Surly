# Review sftp-refuse-the-first-login
key: review-sftp-refuse-the-first-login
kind: review
recipe: sftp-refuse-the-first-login
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: accept with minor findings (self-review)`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `accept with minor findings (self-review)`.
- 2026-12-04 23:28 lane-1: started as reviewer
- 2026-12-04 23:29 lane-1: verify sftp-refuse-the-first-login: exit 0: sftp-refuse-the-first-login: verified
- 2026-12-04 23:29 lane-1: review of sftp-refuse-the-first-login: a separate reviewer run started
- 2026-12-04 23:36 lane-1: review of sftp-refuse-the-first-login: the reviewer run ended after 7 min, exit 0
- 2026-12-04 23:36 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-04 23:37 lane-1: verify sftp-refuse-the-first-login: exit 0: sftp-refuse-the-first-login: verified
- 2026-12-04 23:37 lane-1: gates passed; done
