# Name the Task-returning local functions of part 6, testing an app that sends mail, with the Async suffix (17 recipes)
key: reflow-async-names-06-01-testing-an-app-that-sends-mail
kind: reflow
recipes: [imap-test-a-shared-team-folder-from-an-agent, imap-test-a-shared-team-folder-in-csharp, pop3-empty-mailboxes-after-a-run, smtp-catch-every-address-in-one-mailbox-from-an-agent, smtp-catch-every-address-in-one-mailbox-in-csharp, smtp-check-a-mail-attachment-from-an-agent, smtp-check-the-mail-an-app-sent-from-an-agent, smtp-check-the-mail-an-app-sent-in-csharp, smtp-collect-mail-as-it-arrives, smtp-fail-a-test-on-a-wrong-recipient-from-an-agent, smtp-review-an-apps-mail-against-rules, smtp-route-mail-through-aliases-from-an-agent, smtp-route-mail-through-aliases-in-csharp, smtp-survive-a-temporary-rcpt-failure-from-an-agent, smtp-survive-a-temporary-rcpt-failure-in-csharp, smtp-test-a-password-reset-mail-from-an-agent, smtp-test-a-password-reset-mail-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/01-testing-an-app-that-sends-mail`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 00:03 lane-2: started as author
- 2026-12-08 lane-2 (author): renamed 40 Task/ValueTask-returning local functions to end in Async across the 17 programs (144 lines; declarations, calls and the `CollectDeliveryAsync` method group). Common-word names (`Curl`, `Send`, `Fetch`, `Subjects`) were renamed only where called, so comments naming Curl.Api and .NET's `SmtpClient.Send` are untouched. No recipe.adoc named a renamed function, so none changed; recipe.yml untouched. Gates: `lint.py <17 keys>` 0 findings; `verify.py <17 keys>` (pins .rel/p31) 17/17 verified (.rel/verify-0326.log); `build.py --only <key>` clean for each of the 17. Fresh reviewer: Factory/Reviews/reflow-async-names-06-01-testing-an-app-that-sends-mail.md, verdict accept. Default taken: none. Noted for the operator: smtp-assert-mail-in-an-mstest-fixture in this chapter (not in `recipes:`) still has Task methods without the suffix (`StartServer`, `StopServer`, `ResetStore`, `MailOf`); no open task covers it; appended to Decisions-Inbox. Nothing staged or committed.
- 2026-12-08 00:08 lane-2: verify 17 recipes: 17 verified
- 2026-12-08 00:08 lane-2: reflow review of 17 recipes: a separate reviewer run started
- 2026-12-08 00:11 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-08 00:12 lane-2: verify 17 recipes: 17 verified
- 2026-12-08 00:12 lane-2: gates passed; done
