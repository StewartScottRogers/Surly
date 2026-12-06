# Review oci-check-a-pushed-image-manifest
key: review-oci-check-a-pushed-image-manifest
kind: review
recipe: oci-check-a-pushed-image-manifest
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-05 11:47 lane-1: started as reviewer
- 2026-12-05 11:48 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 11:48 lane-1: started as reviewer
- 2026-12-05 11:48 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 11:48 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 23:58 lane-2: started as reviewer
- 2026-12-05 23:59 lane-2: verify oci-check-a-pushed-image-manifest: exit 0: oci-check-a-pushed-image-manifest: verified
- 2026-12-05 23:59 lane-2: review of oci-check-a-pushed-image-manifest: a separate reviewer run started
- 2026-12-06 00:01 lane-2: review of oci-check-a-pushed-image-manifest: the reviewer run ended after 2 min, exit 0
- 2026-12-06 00:01 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 00:02 lane-2: verify oci-check-a-pushed-image-manifest: exit 0: oci-check-a-pushed-image-manifest: verified
- 2026-12-06 00:02 lane-2: gates passed; done
