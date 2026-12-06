# Review surl-count-the-faults-that-fired
key: review-surl-count-the-faults-that-fired
kind: review
recipe: surl-count-the-faults-that-fired
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 11:41 lane-2: started as reviewer
- 2026-12-05 11:42 lane-2: verify surl-count-the-faults-that-fired: exit 0: surl-count-the-faults-that-fired: verified
- 2026-12-05 11:42 lane-2: review of surl-count-the-faults-that-fired: a separate reviewer run started
- 2026-12-05 13:20 operator: the shift was stopped mid-review; the reviewer's half-finished edits (committed by the other loop in e0eced71, and the cause of the lint failures) were reverted. Resume: run the review again from the start.
- 2026-12-05 23:29 lane-1: started as reviewer
- 2026-12-05 23:30 lane-1: verify surl-count-the-faults-that-fired: exit 0: surl-count-the-faults-that-fired: verified
- 2026-12-05 23:30 lane-1: review of surl-count-the-faults-that-fired: a separate reviewer run started
- 2026-12-05 23:33 lane-1: review of surl-count-the-faults-that-fired: the reviewer run ended after 3 min, exit 0
- 2026-12-05 23:33 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 23:33 lane-1: verify surl-count-the-faults-that-fired: exit 0: surl-count-the-faults-that-fired: verified
- 2026-12-05 23:33 lane-1: gates passed; done
