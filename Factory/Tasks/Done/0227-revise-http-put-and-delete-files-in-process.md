# Revise http-put-and-delete-files-in-process as its review asks
key: revise-http-put-and-delete-files-in-process-2026-12-03
kind: revision
recipe: http-put-and-delete-files-in-process
depends: []
status: done
## Why
The review in 0031-review-http-put-and-delete-files-in-process.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/02-working-servers/chapters/05-driving-a-stand-in-from-csharp/recipes/http-put-and-delete-files-in-process/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-03 runner: written from 0031-review-http-put-and-delete-files-in-process.md's send-back.
- 2026-12-03 19:49 lane-1: started as author
- 2026-12-03 lane-1 (author): finding 1: reworded the claim of `hidden-refused` to say dot files are hidden by default; its program and expected output are unchanged. Finding 2: added the case `client-delete-loosened` (AllowUploads and AllowAnonymous on: the client's DELETE is 405, the file stays), its scenario in files.cs, and a sentence in the Discussion. No configuration is shown that lets a client delete: in the pinned Surl source, HttpRequestAnswerer serves only GET, HEAD and, with uploads, PUT. Findings 3 to 7 were the reviewer's own fixes and are kept. lint.py 0 findings; verify.py verified, 9 of 9 cases, on windows with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8; build.py --only clean. Defaults taken: none. The editorial log is not touched (outside what the author role may change). The fresh review is left to the runner's review lane.
- 2026-12-03 19:51 lane-1: verify http-put-and-delete-files-in-process: exit 0: http-put-and-delete-files-in-process: verified
- 2026-12-03 19:51 lane-1: review of http-put-and-delete-files-in-process: a separate reviewer run started
- 2026-12-03 19:54 lane-1: review of http-put-and-delete-files-in-process: the reviewer run ended after 3 min, exit 0
- 2026-12-03 19:54 lane-1: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, files.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 19:54 lane-1: verify http-put-and-delete-files-in-process: exit 0: http-put-and-delete-files-in-process: verified
- 2026-12-03 19:54 lane-1: gates passed; done
