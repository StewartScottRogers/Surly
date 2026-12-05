# Review smtp-collect-mail-as-it-arrives
key: review-smtp-collect-mail-as-it-arrives
kind: review
recipe: smtp-collect-mail-as-it-arrives
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 10:32 lane-1: started as reviewer
- 2026-12-05 10:33 lane-1: verify smtp-collect-mail-as-it-arrives: exit 0: smtp-collect-mail-as-it-arrives: verified
- 2026-12-05 10:33 lane-1: review of smtp-collect-mail-as-it-arrives: a separate reviewer run started
- 2026-12-05 10:35 lane-1: review of smtp-collect-mail-as-it-arrives: the reviewer run ended after 2 min, exit 0
- 2026-12-05 10:35 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-05 10:36 lane-1: verify smtp-collect-mail-as-it-arrives: exit 0: smtp-collect-mail-as-it-arrives: verified
- 2026-12-05 10:36 lane-1: gates passed; done
