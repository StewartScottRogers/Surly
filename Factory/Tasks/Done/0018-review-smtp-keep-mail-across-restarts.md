# Review smtp-keep-mail-across-restarts
key: review-smtp-keep-mail-across-restarts
kind: review
recipe: smtp-keep-mail-across-restarts
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 15:12 lane-1: started as reviewer
- 2026-12-03 15:12 lane-1: verify smtp-keep-mail-across-restarts: exit 0: smtp-keep-mail-across-restarts: verified
- 2026-12-03 15:13 lane-1: review of smtp-keep-mail-across-restarts: a separate reviewer run started
- 2026-12-03 15:19 lane-1: review of smtp-keep-mail-across-restarts: the reviewer run ended after 6 min, exit 0
- 2026-12-03 15:19 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 15:19 lane-1: verify smtp-keep-mail-across-restarts: exit 0: smtp-keep-mail-across-restarts: verified
- 2026-12-03 15:19 lane-1: reviewed: send back; the findings are revision task 0225-revise-smtp-keep-mail-across-restarts.md
