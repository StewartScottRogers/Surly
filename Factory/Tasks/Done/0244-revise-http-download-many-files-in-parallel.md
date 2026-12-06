# Revise http-download-many-files-in-parallel as its review asks
key: revise-http-download-many-files-in-parallel-2026-12-05
kind: revision
recipe: http-download-many-files-in-parallel
depends: []
status: done
## Why
The review in 0157-review-http-download-many-files-in-parallel.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/06-scenarios/chapters/05-moving-files-through-a-pipeline/recipes/http-download-many-files-in-parallel/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0157-review-http-download-many-files-in-parallel.md's send-back.
- 2026-12-06 01:52 lane-1: started as author
- 2026-12-06 lane-1 author: items 1 and 2 fixed in recipe.yml claim text (removed "in groups of eight", now "no more than six at a time"; replaced "empty body" with "with -f curl saves nothing for them"). Items 3 and 4 left as the review left them (no case; prose already says so). Item 5: sourced .rel/p26/env.sh before verify. lint 0 findings; verify 6 of 6 verified (review's extra case included); build --only clean. Defaults taken: none. The fresh-review acceptance box is the runner's review lane's, left unticked.
- 2026-12-06 01:53 lane-1: verify http-download-many-files-in-parallel: exit 0: http-download-many-files-in-parallel: verified
- 2026-12-06 01:53 lane-1: review of http-download-many-files-in-parallel: a separate reviewer run started
- 2026-12-06 01:54 lane-1: review of http-download-many-files-in-parallel: the reviewer run ended after 1 min, exit 0
- 2026-12-06 01:54 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:54 lane-1: verify http-download-many-files-in-parallel: exit 0: http-download-many-files-in-parallel: verified
- 2026-12-06 01:54 lane-1: gates passed; done
