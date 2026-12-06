# Review coap-watch-a-resource-change-from-an-agent
key: review-coap-watch-a-resource-change-from-an-agent
kind: review
recipe: coap-watch-a-resource-change-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 09:09 lane-1: verify coap-watch-a-resource-change-from-an-agent: exit 0: coap-watch-a-resource-change-from-an-agent: verified
- 2026-12-05 09:09 lane-1: review of coap-watch-a-resource-change-from-an-agent: a separate reviewer run started
- 2026-12-05 lane-1: stopped mid-review for a reboot; the reviewer's uncommitted edits were discarded. Resume: run the review again from the start.
- 2026-12-05 09:17 lane-1: review of coap-watch-a-resource-change-from-an-agent: the reviewer run ended after 8 min, exit 0
- 2026-12-05 09:17 lane-1: failed (run cut short; not counted): gate review_lane: the reviewer did not write Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/coap-watch-a-resource-change-from-an-agent/review.md
- 2026-12-05 15:10 operator: the 09:17 lines had overwritten this whole file (a reviewer run was still going when the task was reset, and its end wrote them over the file); the file is restored and the failure is not counted. Run the review again from the start.
- 2026-12-05 15:49 lane-1: started as reviewer
- 2026-12-05 15:50 lane-1: verify coap-watch-a-resource-change-from-an-agent: exit 0: coap-watch-a-resource-change-from-an-agent: verified
- 2026-12-05 15:50 lane-1: review of coap-watch-a-resource-change-from-an-agent: a separate reviewer run started
- 2026-12-05 15:54 lane-1: review of coap-watch-a-resource-change-from-an-agent: the reviewer run ended after 4 min, exit 0
- 2026-12-05 15:54 lane-1: the reviewer changed .generated/solution.adoc, observe.cs, recipe.adoc; lint, verify and build again
- 2026-12-05 15:55 lane-1: verify coap-watch-a-resource-change-from-an-agent: exit 0: coap-watch-a-resource-change-from-an-agent: verified
- 2026-12-05 15:55 lane-1: gates passed; done
