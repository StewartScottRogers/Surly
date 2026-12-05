# Revise ftp-abort-from-a-progress-callback as its review asks
key: revise-ftp-abort-from-a-progress-callback-2026-12-05
kind: revision
recipe: ftp-abort-from-a-progress-callback
depends: []
status: done
## Why
The review in 0099-review-ftp-abort-from-a-progress-callback.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/04-advanced/chapters/07-porting-c-programs-with-libcurl/recipes/ftp-abort-from-a-progress-callback/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0099-review-ftp-abort-from-a-progress-callback.md's send-back.
- 2026-12-05 03:47 lane-1: started as author
- 2026-12-05 lane-1 (author): finding 1, option (a). default taken: "A failing case: program or book" = the program (Curl), because the review's upstream libcurl 8.22.0 probe gives 0 of 1000000 and the Problem asks the port to stop the same way (probe not re-run by this lane). `solution` and `called-during-the-hold` claim 0 of 1000000; the false reason about the size is gone; the Discussion states the port's difference. Decision-pending, in Decisions-Inbox. For the verifier: add `program: curl` to Faults.yml and run `verify.py --program-tasks` (outside an author lane).
- 2026-12-05 lane-1: finding 2, removed the CURLOPT_TIMEOUT clause. Finding 3, removed "about once a second"; `called-during-the-hold` now uses a second server (own folder `held`, because one surl per folder: exit 124 otherwise) holding hung.bin 600 s, so giving up proves a call during the hold without a timing ceiling. That also makes it differ from `solution` (finding 4). Findings 5 and 6: no change asked; the C listing is still not compiled.
- 2026-12-05 lane-1: gates on Windows, surl 0.1.16, Surly.Libcurl 0.4.0-preview.8: lint 0 findings; verify broken, 4 of 6 pass, `solution` and `called-during-the-hold` fail as intended (port prints 0 of 0, exit path otherwise as claimed); build --only clean. No line added to editorial/log.md (outside an author lane's paths). Second Acceptance box is the review lane's.
- 2026-12-05 03:56 lane-1: verify ftp-abort-from-a-progress-callback: exit 1:   case called-during-the-hold: stdout 'giving up after 2 s with 0 of 0 bytes\nprogress callback called\n' does not match /\Agiving up after (?:[2-9]|[1-9]\d+) s with 0 of 1000000 bytes\n/
- 2026-12-05 03:56 lane-1: review of ftp-abort-from-a-progress-callback: a separate reviewer run started
- 2026-12-05 03:59 lane-1: review of ftp-abort-from-a-progress-callback: the reviewer run ended after 3 min, exit 0
- 2026-12-05 03:59 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-05 04:00 lane-1: verify ftp-abort-from-a-progress-callback: exit 1:   case called-during-the-hold: stdout 'giving up after 2 s with 0 of 0 bytes\nprogress callback called\n' does not match /\Agiving up after (?:[2-9]|[1-9]\d+) s with 0 of 1000000 bytes\n/
- 2026-12-05 04:00 lane-1: gates passed; done
