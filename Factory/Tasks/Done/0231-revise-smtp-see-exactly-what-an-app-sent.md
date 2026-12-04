# Revise smtp-see-exactly-what-an-app-sent as its review asks
key: revise-smtp-see-exactly-what-an-app-sent-2026-12-04
kind: revision
recipe: smtp-see-exactly-what-an-app-sent
depends: []
status: done
## Why
The review in 0071-review-smtp-see-exactly-what-an-app-sent.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/02-working-servers/chapters/12-diagnosing-from-what-was-recorded/recipes/smtp-see-exactly-what-an-app-sent/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-04 runner: written from 0071-review-smtp-see-exactly-what-an-app-sent.md's send-back.
- 2026-12-04 13:56 lane-1: started as author
- 2026-12-04 lane-1 (author): findings 1-4 satisfied, and the comment finding 5 left in recipe.yml fixed. 1: `app-sees-success` merged into the `solution` case, which sends and then reads the trace; generated run.sh and run.ps1 both run alone on other ports, exit 0, and print the block (run.ps1 needs PowerShell 7 for `&&`). 2: dialogue.sh joins the 64-byte pieces using offsets and block size; order.eml has a longer Subject; new case `long-line-in-pieces`. A hand probe with 2011 body lines up to 200 bytes joined all to their right length (the one difference was the wire's dot-stuffing). 3: dialogue.sh says `no SMTP exchange in TRACE` and exits 1; new case `no-exchange`, using a second server `quiet` with `ready: none` so no port probe makes an exchange. 4: dropped 'Delivery is asynchronous'; kept the time and made `stored-adds-headers` match the date. lint.py 0 findings; verify.py verified against surl 0.1.16, curl 8.22.0 (.rel/p23) on Windows; build.py --only clean. default taken: of finding 2's two remedies, joined the pieces (most reasonable reading); no decision-pending question. editorial/log.md not touched (outside the author lane's folders). review.md left for the review lane.
- 2026-12-04 14:00 lane-1: verify smtp-see-exactly-what-an-app-sent: exit 0: smtp-see-exactly-what-an-app-sent: verified
- 2026-12-04 14:00 lane-1: review of smtp-see-exactly-what-an-app-sent: a separate reviewer run started
- 2026-12-04 14:02 lane-1: review of smtp-see-exactly-what-an-app-sent: the reviewer run ended after 2 min, exit 0
- 2026-12-04 14:02 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-04 14:03 lane-1: verify smtp-see-exactly-what-an-app-sent: exit 0: smtp-see-exactly-what-an-app-sent: verified
- 2026-12-04 14:03 lane-1: gates passed; done
