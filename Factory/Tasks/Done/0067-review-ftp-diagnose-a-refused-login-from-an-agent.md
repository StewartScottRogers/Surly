# Review ftp-diagnose-a-refused-login-from-an-agent
key: review-ftp-diagnose-a-refused-login-from-an-agent
kind: review
recipe: ftp-diagnose-a-refused-login-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-04 10:35 lane-1: started as reviewer
- 2026-12-04 10:35 lane-1: verify ftp-diagnose-a-refused-login-from-an-agent: exit 0: ftp-diagnose-a-refused-login-from-an-agent: verified
- 2026-12-04 10:35 lane-1: review of ftp-diagnose-a-refused-login-from-an-agent: a separate reviewer run started
- 2026-12-04 10:37 lane-1: review of ftp-diagnose-a-refused-login-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-04 10:37 lane-1: the reviewer changed diagnose-login.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-04 10:38 lane-1: verify ftp-diagnose-a-refused-login-from-an-agent: exit 0: ftp-diagnose-a-refused-login-from-an-agent: verified
- 2026-12-04 10:38 lane-1: gates passed; done
