# Give the helper and lifecycle methods of smtp-assert-mail-in-an-mstest-fixture the Async suffix
key: revise-smtp-assert-mail-in-an-mstest-fixture-async-names
kind: revision
recipe: smtp-assert-mail-in-an-mstest-fixture
depends: []
status: done
## Why
The author's Async rule (Book/editorial/log.md, 2026-12-07, inbox 0305) was refined on 2026-12-08 (inbox 0327, answer "1"): MSTest test methods, named as behaviour sentences, are exempt; every other Task-returning method of the book's own ends in Async, MSTest lifecycle methods included. The operator's first scan missed this recipe's `public` methods (inbox 0326): `StartServer`, `StopServer`, `ResetStore` and `MailOf` in mail-fixture.cs.
## Acceptance
- [x] `StartServer`, `StopServer`, `ResetStore` and `MailOf` become `StartServerAsync`, `StopServerAsync`, `ResetStoreAsync` and `MailOfAsync`, with every call renamed; the `[TestMethod]` methods keep their names
- [x] Nothing else changes; behaviour and output unchanged; `recipe.yml` changed only if it names a renamed method
- [x] `recipe.adoc` updated wherever it names a renamed method
- [x] C# changes follow the human-readable-csharp skill
- [ ] lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-08 operator: filed from the author's answer to Decisions-Inbox 0326 and 0327.
- 2026-12-08 05:22 lane-1: started as author
- 2026-12-08 lane-1 (author): renamed StartServer, StopServer, ResetStore and MailOf in mail-fixture.cs to StartServerAsync, StopServerAsync, ResetStoreAsync and MailOfAsync, with the one call (MailOfAsync in AssertMailAsync); the two [TestMethod] names kept. recipe.adoc and recipe.yml name none of the four, so they are unchanged. lint.py <key>: 0 findings; verify.py <key> on pins p31: verified (.rel/verify-0338.log); build.py --only <key>: clean. Last Acceptance box left for the runner's review lane. No defaults taken.
- 2026-12-08 05:24 lane-1: verify smtp-assert-mail-in-an-mstest-fixture: exit 0: smtp-assert-mail-in-an-mstest-fixture: verified
- 2026-12-08 05:24 lane-1: review of smtp-assert-mail-in-an-mstest-fixture: a separate reviewer run started
- 2026-12-08 05:25 lane-1: review of smtp-assert-mail-in-an-mstest-fixture: the reviewer run ended after 1 min, exit 0
- 2026-12-08 05:25 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-08 05:25 lane-1: verify smtp-assert-mail-in-an-mstest-fixture: exit 0: smtp-assert-mail-in-an-mstest-fixture: verified
- 2026-12-08 05:25 lane-1: gates passed; done
