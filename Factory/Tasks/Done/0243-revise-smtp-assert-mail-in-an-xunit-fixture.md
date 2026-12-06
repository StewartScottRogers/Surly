# Revise smtp-assert-mail-in-an-xunit-fixture as its review asks
key: revise-smtp-assert-mail-in-an-xunit-fixture-2026-12-05
kind: revision
recipe: smtp-assert-mail-in-an-xunit-fixture
depends: []
status: done
## Why
The review in 0149-review-smtp-assert-mail-in-an-xunit-fixture.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/06-scenarios/chapters/01-testing-an-app-that-sends-mail/recipes/smtp-assert-mail-in-an-xunit-fixture/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0149-review-smtp-assert-mail-in-an-xunit-fixture.md's send-back.
- 2026-12-06 01:47 lane-2: started as author
- 2026-12-06 lane-2: author done. 1: catch-all mailbox + `MailCatchAlls`, in `Owners`, explained; case `stranger`. Outside-domain recipient: no claim made. 2: took option (b): MailFixture is public, parameterless, `InitializeAsync`/`DisposeAsync`; Discussion names the three lines xUnit adds and says the recipe does not run xUnit; `xunit-shared-context` added to the bibliography. 3: case `wrong-person`. 4: sentence deleted. 5: loop on `HasMore`/`afterUid`; claim narrowed to the INBOX of four named mailboxes. 6: example.com path explained (EHLO name); CurlResponse: states the program only disposes the body, no claim on refusals. 7: noted, no change. Gates: lint 0 findings; verify 5 of 5 pass on windows; build --only clean. default taken: option (b) for finding 2 (decision-pending, inbox). Review lane not yet run; second Acceptance box left for the runner.
- 2026-12-06 01:50 lane-2: verify smtp-assert-mail-in-an-xunit-fixture: exit 0: smtp-assert-mail-in-an-xunit-fixture: verified
- 2026-12-06 01:50 lane-2: review of smtp-assert-mail-in-an-xunit-fixture: a separate reviewer run started
- 2026-12-06 01:52 lane-2: review of smtp-assert-mail-in-an-xunit-fixture: the reviewer run ended after 2 min, exit 0
- 2026-12-06 01:52 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:52 lane-2: verify smtp-assert-mail-in-an-xunit-fixture: exit 0: smtp-assert-mail-in-an-xunit-fixture: verified
- 2026-12-06 01:52 lane-2: gates passed; done
