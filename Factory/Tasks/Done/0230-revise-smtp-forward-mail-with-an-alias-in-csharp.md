# Revise smtp-forward-mail-with-an-alias-in-csharp as its review asks
key: revise-smtp-forward-mail-with-an-alias-in-csharp-2026-12-03
kind: revision
recipe: smtp-forward-mail-with-an-alias-in-csharp
depends: []
status: done
## Why
The review in 0051-review-smtp-forward-mail-with-an-alias-in-csharp.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/02-working-servers/chapters/08-routing-mail-for-a-domain/recipes/smtp-forward-mail-with-an-alias-in-csharp/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-03 runner: written from 0051-review-smtp-forward-mail-with-an-alias-in-csharp.md's send-back.
- 2026-12-04 02:45 lane-1: started as author
- 2026-12-04 lane-1 (author): findings 1-4 satisfied. 1: `to-field-kept` now claims only what Ann's copy shows. 2: `MailAliases` is the Problem's and Solution's way and the program's default; the `AdditionalArguments` spelling is the variant, case `property` replaced by `additional-arguments`. 3: the Discussion gives a reason for each of the three refusals and says the `--mail-alias` documentation names no option that allows them; added cases `unknown-address-is-discarded` and `outside-address-is-refused` for what a running server does. No source gives a reason for the alias-that-is-also-a-mailbox refusal beyond what the two options do, so none further is written. 4: the ordering reliance and the marker mail are gone; `one-copy-per-mailbox` reads the counts right after the second `250`, and the new case `stored-before-the-250` shows the store holds the message by then (also seen in `SmtpSession.DeliverAsync` in the `.rel/p23` source). The "delivery is asynchronous" sentence was rewritten to match. Note 13: `build.py --only` run. Note 14: `verified.yml` left to the runner. Pins `.rel/p23` (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8), Windows, 92 GB free before verify: lint 0 findings, verify verified 14 of 14, build clean. Defaults taken: none. No editorial log line (outside the author lane's paths). The second Acceptance box is the review lane's. Not examined: the `smtp-catch-mail-for-unknown-addresses` C# and agent recipes also say "Deliveries happen in order".
- 2026-12-04 02:48 lane-1: verify smtp-forward-mail-with-an-alias-in-csharp: exit 0: smtp-forward-mail-with-an-alias-in-csharp: verified
- 2026-12-04 02:48 lane-1: review of smtp-forward-mail-with-an-alias-in-csharp: a separate reviewer run started
- 2026-12-04 02:52 lane-1: review of smtp-forward-mail-with-an-alias-in-csharp: the reviewer run ended after 3 min, exit 0
- 2026-12-04 02:52 lane-1: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, forward-mail.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-04 02:52 lane-1: verify smtp-forward-mail-with-an-alias-in-csharp: exit 0: smtp-forward-mail-with-an-alias-in-csharp: verified
- 2026-12-04 02:52 lane-1: gates passed; done
