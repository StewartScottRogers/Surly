# Revise smtp-confirm-a-delivery-without-polling-from-an-agent as its review asks
key: revise-smtp-confirm-a-delivery-without-polling-from-an-agent-2026-12-03
kind: revision
recipe: smtp-confirm-a-delivery-without-polling-from-an-agent
depends: []
status: done
## Why
The review in 0044-review-smtp-confirm-a-delivery-without-polling-from-an-agent.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/02-working-servers/chapters/06-driving-a-stand-in-from-an-agent/recipes/smtp-confirm-a-delivery-without-polling-from-an-agent/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-03 runner: written from 0044-review-smtp-confirm-a-delivery-without-polling-from-an-agent.md's send-back.
- 2026-12-04 02:35 lane-1: started as author
- 2026-12-04 lane-1 (author): finding 1: confirm-delivery.cs now asks get_events with after_sequence until has_more is false; the Discussion says one answer is a page; new cases more-than-one-page (120 old messages, delivery at UID 122) and first-page-only (the mistake: UID 101). Finding 2: the Discussion names --mail-catch-all and points to smtp-catch-mail-for-unknown-addresses-from-an-agent, which proves it (the review allows a pointer; no new case here). Findings 3-10 needed nothing from the author. Gates on windows with .rel/p23: lint.py 0 findings, verify.py verified, build.py --only clean. Defaults taken: none from Policy/Defaults.md; walked get_events unnarrowed, since narrowing does not remove the need to walk; did not edit review.md or Book/editorial/log.md (outside the author lane in Lanes.md). The second Acceptance box is the review lane's.
- 2026-12-04 02:38 lane-1: verify smtp-confirm-a-delivery-without-polling-from-an-agent: exit 0: smtp-confirm-a-delivery-without-polling-from-an-agent: verified
- 2026-12-04 02:38 lane-1: review of smtp-confirm-a-delivery-without-polling-from-an-agent: a separate reviewer run started
- 2026-12-04 02:40 lane-1: review of smtp-confirm-a-delivery-without-polling-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-04 02:40 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-04 02:40 lane-1: verify smtp-confirm-a-delivery-without-polling-from-an-agent: exit 0: smtp-confirm-a-delivery-without-polling-from-an-agent: verified
- 2026-12-04 02:40 lane-1: gates passed; done
