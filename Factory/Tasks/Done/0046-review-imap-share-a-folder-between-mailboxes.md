# Review imap-share-a-folder-between-mailboxes
key: review-imap-share-a-folder-between-mailboxes
kind: review
recipe: imap-share-a-folder-between-mailboxes
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 22:11 lane-1: started as reviewer
- 2026-12-03 22:11 lane-1: verify imap-share-a-folder-between-mailboxes: exit 0: imap-share-a-folder-between-mailboxes: verified
- 2026-12-03 22:11 lane-1: review of imap-share-a-folder-between-mailboxes: a separate reviewer run started
- 2026-12-03 22:13 lane-1: review of imap-share-a-folder-between-mailboxes: the reviewer run ended after 2 min, exit 0
- 2026-12-03 22:13 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 22:13 lane-1: verify imap-share-a-folder-between-mailboxes: exit 0: imap-share-a-folder-between-mailboxes: verified
- 2026-12-03 22:13 lane-1: gates passed; done
