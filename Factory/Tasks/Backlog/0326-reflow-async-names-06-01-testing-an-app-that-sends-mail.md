# Name the Task-returning local functions of part 6, testing an app that sends mail, with the Async suffix (17 recipes)
key: reflow-async-names-06-01-testing-an-app-that-sends-mail
kind: reflow
recipes: [imap-test-a-shared-team-folder-from-an-agent, imap-test-a-shared-team-folder-in-csharp, pop3-empty-mailboxes-after-a-run, smtp-catch-every-address-in-one-mailbox-from-an-agent, smtp-catch-every-address-in-one-mailbox-in-csharp, smtp-check-a-mail-attachment-from-an-agent, smtp-check-the-mail-an-app-sent-from-an-agent, smtp-check-the-mail-an-app-sent-in-csharp, smtp-collect-mail-as-it-arrives, smtp-fail-a-test-on-a-wrong-recipient-from-an-agent, smtp-review-an-apps-mail-against-rules, smtp-route-mail-through-aliases-from-an-agent, smtp-route-mail-through-aliases-in-csharp, smtp-survive-a-temporary-rcpt-failure-from-an-agent, smtp-survive-a-temporary-rcpt-failure-in-csharp, smtp-test-a-password-reset-mail-from-an-agent, smtp-test-a-password-reset-mail-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/01-testing-an-app-that-sends-mail`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
