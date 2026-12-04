# Revise smtp-forward-mail-with-an-alias as its review asks
key: revise-smtp-forward-mail-with-an-alias-2026-12-03
kind: revision
recipe: smtp-forward-mail-with-an-alias
depends: []
status: done
## Why
The review in 0049-review-smtp-forward-mail-with-an-alias.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/02-working-servers/chapters/08-routing-mail-for-a-domain/recipes/smtp-forward-mail-with-an-alias/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-03 runner: written from 0049-review-smtp-forward-mail-with-an-alias.md's send-back.
- 2026-12-04 02:40 lane-1: started as author
- 2026-12-04 lane-1 (author): finding 1 satisfied: `to-field-kept` now claims only what Ann's To field shows. Note 12 taken: the Discussion gives a reason for the unknown-target and outside-domain refusals and says the `--mail-alias` documentation names no loosening option; no source gives a reason for the alias-that-is-also-a-mailbox refusal beyond what the two options do, so none further is written. Added cases `unknown-address-is-discarded` and `outside-address-is-refused` (exit 55 added to exit-codes). Note 13: rebuilt with `build.py --only`. Note 14: `verified.yml` left to the runner. Pins `.rel/p23` (surl 0.1.16, curl 8.22.0), Windows: lint 0 findings, verify verified 11 of 11. Defaults taken: none. The second Acceptance box is the review lane's.
- 2026-12-04 02:43 lane-1: verify smtp-forward-mail-with-an-alias: exit 0: smtp-forward-mail-with-an-alias: verified
- 2026-12-04 02:43 lane-1: review of smtp-forward-mail-with-an-alias: a separate reviewer run started
- 2026-12-04 02:44 lane-1: review of smtp-forward-mail-with-an-alias: the reviewer run ended after 1 min, exit 0
- 2026-12-04 02:44 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-04 02:45 lane-1: verify smtp-forward-mail-with-an-alias: exit 0: smtp-forward-mail-with-an-alias: verified
- 2026-12-04 02:45 lane-1: gates passed; done
