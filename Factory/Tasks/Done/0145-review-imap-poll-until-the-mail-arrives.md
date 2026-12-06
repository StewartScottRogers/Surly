# Review imap-poll-until-the-mail-arrives
key: review-imap-poll-until-the-mail-arrives
kind: review
recipe: imap-poll-until-the-mail-arrives
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 10:19 lane-1: started as reviewer
- 2026-12-05 10:19 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/rediss-log-in-over-tls/recipe.yml:115: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 10:19 lane-1: started as reviewer
- 2026-12-05 10:19 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/rediss-log-in-over-tls/recipe.yml:115: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 10:19 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 18:19 lane-2: started as reviewer
- 2026-12-05 18:20 lane-2: verify imap-poll-until-the-mail-arrives: exit 0: imap-poll-until-the-mail-arrives: verified
- 2026-12-05 18:20 lane-2: review of imap-poll-until-the-mail-arrives: a separate reviewer run started
- 2026-12-05 18:27 lane-2: review of imap-poll-until-the-mail-arrives: the reviewer run ended after 7 min, exit 0
- 2026-12-05 18:27 lane-2: the reviewer changed .generated/attributes.adoc, .generated/claims.adoc, .generated/solution.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-05 18:27 lane-2: verify imap-poll-until-the-mail-arrives: exit 0: imap-poll-until-the-mail-arrives: verified
- 2026-12-05 18:27 lane-2: reviewed: send back; the findings are revision task 0241-revise-imap-poll-until-the-mail-arrives.md
