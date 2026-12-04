# Review ftp-list-and-upload-in-csharp
key: review-ftp-list-and-upload-in-csharp
kind: review
recipe: ftp-list-and-upload-in-csharp
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: drafted, ready for review`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `drafted, ready for review`.
- 2026-12-03 16:32 lane-1: started as reviewer
- 2026-12-03 16:32 lane-1: verify ftp-list-and-upload-in-csharp: exit 0: ftp-list-and-upload-in-csharp: verified
- 2026-12-03 16:32 lane-1: review of ftp-list-and-upload-in-csharp: a separate reviewer run started
- 2026-12-03 reviewer: review.md written, accept with fixes; corrected a false claim (CurlFtpOptions.ListOnly exists), added case names-only; lint 0 findings, verify 8/8 on windows, build completed. Nothing committed.
- 2026-12-03 16:45 lane-1: review of ftp-list-and-upload-in-csharp: the reviewer run ended after 12 min, exit 0
- 2026-12-03 16:45 lane-1: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, list-and-upload.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 16:45 lane-1: verify ftp-list-and-upload-in-csharp: exit 0: ftp-list-and-upload-in-csharp: verified
- 2026-12-03 16:45 lane-1: gates passed; done
