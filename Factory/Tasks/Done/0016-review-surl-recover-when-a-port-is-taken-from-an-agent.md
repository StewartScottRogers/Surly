# Review surl-recover-when-a-port-is-taken-from-an-agent
key: review-surl-recover-when-a-port-is-taken-from-an-agent
kind: review
recipe: surl-recover-when-a-port-is-taken-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 15:08 lane-1: started as reviewer
- 2026-12-03 15:09 lane-1: verify surl-recover-when-a-port-is-taken-from-an-agent: exit 0: surl-recover-when-a-port-is-taken-from-an-agent: verified
- 2026-12-03 15:09 lane-1: review of surl-recover-when-a-port-is-taken-from-an-agent: a separate reviewer run started
- 2026-12-03 15:10 lane-1: review of surl-recover-when-a-port-is-taken-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-03 15:10 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-03 15:10 lane-1: verify surl-recover-when-a-port-is-taken-from-an-agent: exit 0: surl-recover-when-a-port-is-taken-from-an-agent: verified
- 2026-12-03 15:10 lane-1: gates passed; done
