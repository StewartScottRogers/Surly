# Revise smtp-send-to-several-recipients as its review asks
key: revise-smtp-send-to-several-recipients-2026-12-03
kind: revision
recipe: smtp-send-to-several-recipients
depends: []
status: done
## Why
The review in 0024-review-smtp-send-to-several-recipients.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/02-working-servers/chapters/02-running-a-mail-server/recipes/smtp-send-to-several-recipients/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-03 runner: written from 0024-review-smtp-send-to-several-recipients.md's send-back.
- 2026-12-03 19:45 lane-1: started as author
- 2026-12-03 lane-1 (author): findings 1-4 satisfied. 1-3: the "asynchronous" paragraph, every --retry wait and extra UID 1 fetch, and the Ivy ordering sentence are gone; Ivy's mailbox went with them, being only a marker. The searches' `* SEARCH 1` is now called message number 1, not UID 1. 4: the Discussion says why a domain not named is refused and what admits it, with a second server (two-domains) and case second-domain-admits. Minor fixes and added cases from the review kept. lint 0 findings; verify.py: verified, 13/13 on windows (surl 0.1.16, curl 8.22.0, .rel/p23); build.py --only clean. No policy default taken. No editorial log line (outside the author lane's paths). The fresh review is the runner's, so that box is left open. The twins' "asynchronous" paragraphs (review item 13) were not touched.
- 2026-12-03 19:47 lane-1: verify smtp-send-to-several-recipients: exit 0: smtp-send-to-several-recipients: verified
- 2026-12-03 19:47 lane-1: review of smtp-send-to-several-recipients: a separate reviewer run started
- 2026-12-03 19:48 lane-1: review of smtp-send-to-several-recipients: the reviewer run ended after 2 min, exit 0
- 2026-12-03 19:48 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 19:49 lane-1: verify smtp-send-to-several-recipients: exit 0: smtp-send-to-several-recipients: verified
- 2026-12-03 19:49 lane-1: gates passed; done
