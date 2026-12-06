# Revise imap-poll-until-the-mail-arrives as its review asks
key: revise-imap-poll-until-the-mail-arrives-2026-12-05
kind: revision
recipe: imap-poll-until-the-mail-arrives
depends: []
status: done
## Why
The review in 0145-review-imap-poll-until-the-mail-arrives.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/06-scenarios/chapters/01-testing-an-app-that-sends-mail/recipes/imap-poll-until-the-mail-arrives/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0145-review-imap-poll-until-the-mail-arrives.md's send-back.
- 2026-12-06 01:39 lane-2: started as author
- 2026-12-06 lane-2 author: finding 1 satisfied by reporting a message number (script prints `found: message N`; both cases' claims and stdout, and two Discussion sentences, changed; added a sentence that plain SEARCH numbers are sequence numbers, not UIDs). Finding 2: default taken, kept the qualification and said why `-m` is left out (a stall case cannot be written cheaply, and a claim with no case is not written). Finding 3: added rfc3501 to the bibliography, cited it in place of rfc9051 for the `* SEARCH` answer. lint 0 findings; verify: verified (6 of 6); build --only clean. Fresh review left to the runner.
- 2026-12-06 01:41 lane-2: verify imap-poll-until-the-mail-arrives: exit 0: imap-poll-until-the-mail-arrives: verified
- 2026-12-06 01:41 lane-2: review of imap-poll-until-the-mail-arrives: a separate reviewer run started
- 2026-12-06 01:43 lane-2: review of imap-poll-until-the-mail-arrives: the reviewer run ended after 1 min, exit 0
- 2026-12-06 01:43 lane-2: gates passed; done
