# Revise surl-recover-a-pipeline-from-a-midway-fault as its review asks
key: revise-surl-recover-a-pipeline-from-a-midway-fault-2026-12-05
kind: revision
recipe: surl-recover-a-pipeline-from-a-midway-fault
depends: []
status: done
## Why
The review in 0167-review-surl-recover-a-pipeline-from-a-midway-fault.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/06-scenarios/chapters/05-moving-files-through-a-pipeline/recipes/surl-recover-a-pipeline-from-a-midway-fault/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0167-review-surl-recover-a-pipeline-from-a-midway-fault.md's send-back.
- 2026-12-05 12:23 lane-1: started as author
- 2026-12-05 lane-1 (author): findings 1-4 satisfied.
  1: rule is now times=1; `restart: [main]` before retry-alone-is-not-enough and solution (not a second server: surl refuses a second process on one store). run.sh, copied to an empty folder with only the ports changed and curl bound to SURLY_CURL, printed `/2026-11-26.csv 0 1` and exited 0 (Git Bash needed MSYS2_ARG_CONV_EXCL=/CN= for openssl's -subj). three-cuts still counts 3 because a restart appends to surl.log; Discussion and servers comment brought into line; first-two-once unchanged and passes. No first-two-once or other case depends on a shared fault count now.
  2: -f added to every S3 transfer of the pipeline; new case s3-refusal-fails (wrong secret, 403, exit 22).
  3: Discussion says uploads are refused unless --allow-uploads, citing surl-readme.
  4: fail-early-stops now runs curl alone and expects exit 9; fail-early-leaves-no-staging checks staging.
  Gates on windows with .rel/p23: verify.py: verified (13 cases); build.py --only: clean; lint.py: 1 finding, in another recipe (surl-count-the-faults-that-fired/recipe.yml:48, not this task's), none in this one. review.md left for the review lane.
  Default taken: none from Policy/Defaults.md.
- 2026-12-05 12:26 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 12:26 lane-1: started as author
- 2026-12-05 lane-1 (author), second run: findings 1-4 are still in place from the first run; recipe unchanged this run. Rechecked on windows with .rel/p23: verify.py: verified; build.py --only: clean; lint.py: exit 1, the same single finding in surl-count-the-faults-that-fired/recipe.yml:48 (task 0195's uncommitted case plaintext-refused), none in this recipe. An author lane may not edit that recipe, so the lint gate is not met and will fail again until it is fixed. Default taken: the other recipe left alone (Lanes.md: author must not change any other recipe); decision-pending, appended to Decisions-Inbox.md.
- 2026-12-05 12:28 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 12:28 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-06 01:31 lane-2: started as author
- 2026-12-06 lane-2 (author): findings 1-4 were already applied in the first run and are still in place; recipe unchanged this run. Rechecked on windows (env.sh not sourced; binaries as the runner set them): verify.py: verified; build.py --only: clean; lint.py (whole book): 0 findings. review.md is still the old send-back, left for the review lane. Default taken: none from Policy/Defaults.md.
- 2026-12-06 01:32 lane-2: verify surl-recover-a-pipeline-from-a-midway-fault: exit 0: surl-recover-a-pipeline-from-a-midway-fault: verified
- 2026-12-06 01:32 lane-2: review of surl-recover-a-pipeline-from-a-midway-fault: a separate reviewer run started
- 2026-12-06 01:33 lane-2: review of surl-recover-a-pipeline-from-a-midway-fault: the reviewer run ended after 1 min, exit 0
- 2026-12-06 01:33 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:33 lane-2: verify surl-recover-a-pipeline-from-a-midway-fault: exit 0: surl-recover-a-pipeline-from-a-midway-fault: verified
- 2026-12-06 01:33 lane-2: gates passed; done
