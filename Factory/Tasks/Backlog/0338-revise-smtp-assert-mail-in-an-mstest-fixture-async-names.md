# Give the helper and lifecycle methods of smtp-assert-mail-in-an-mstest-fixture the Async suffix
key: revise-smtp-assert-mail-in-an-mstest-fixture-async-names
kind: revision
recipe: smtp-assert-mail-in-an-mstest-fixture
depends: []
status: ready
## Why
The author's Async rule (Book/editorial/log.md, 2026-12-07, inbox 0305) was refined on 2026-12-08 (inbox 0327, answer "1"): MSTest test methods, named as behaviour sentences, are exempt; every other Task-returning method of the book's own ends in Async, MSTest lifecycle methods included. The operator's first scan missed this recipe's `public` methods (inbox 0326): `StartServer`, `StopServer`, `ResetStore` and `MailOf` in mail-fixture.cs.
## Acceptance
- [ ] `StartServer`, `StopServer`, `ResetStore` and `MailOf` become `StartServerAsync`, `StopServerAsync`, `ResetStoreAsync` and `MailOfAsync`, with every call renamed; the `[TestMethod]` methods keep their names
- [ ] Nothing else changes; behaviour and output unchanged; `recipe.yml` changed only if it names a renamed method
- [ ] `recipe.adoc` updated wherever it names a renamed method
- [ ] C# changes follow the human-readable-csharp skill
- [ ] lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-08 operator: filed from the author's answer to Decisions-Inbox 0326 and 0327.
