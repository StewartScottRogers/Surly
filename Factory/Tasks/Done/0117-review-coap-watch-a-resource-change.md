# Review coap-watch-a-resource-change
key: review-coap-watch-a-resource-change
kind: review
recipe: coap-watch-a-resource-change
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 08:56 lane-1: started as reviewer
- 2026-12-05 08:58 lane-1: verify coap-watch-a-resource-change: exit 0: coap-watch-a-resource-change: verified
- 2026-12-05 08:58 lane-1: review of coap-watch-a-resource-change: a separate reviewer run started
- 2026-12-05 09:10 lane-1: stopped mid-review for a reboot; the reviewer's edits so far are committed in a766b46b. Resume: run the review again from the start.
- 2026-12-05 09:20 lane-1: started as reviewer
- 2026-12-05 09:23 lane-1: verify coap-watch-a-resource-change: exit 0: coap-watch-a-resource-change: verified
- 2026-12-05 09:23 lane-1: review of coap-watch-a-resource-change: a separate reviewer run started
- 2026-12-05 09:33 lane-1: review of coap-watch-a-resource-change: the reviewer run ended after 10 min, exit 0
- 2026-12-05 09:33 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 09:36 lane-1: verify coap-watch-a-resource-change: exit 0: coap-watch-a-resource-change: verified
- 2026-12-05 09:36 lane-1: gates passed; done
