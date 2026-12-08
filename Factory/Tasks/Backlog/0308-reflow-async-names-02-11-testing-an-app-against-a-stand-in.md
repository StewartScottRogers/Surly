# Name the Task-returning local functions of part 2, testing an app against a stand in, with the Async suffix (17 recipes)
key: reflow-async-names-02-11-testing-an-app-against-a-stand-in
kind: reflow
recipes: [ftp-check-an-app-cleaned-up-from-an-agent, ftp-check-an-app-cleaned-up-in-csharp, ftp-check-an-app-uploaded-the-right-file-from-an-agent, ftp-check-an-app-uploaded-the-right-file-in-csharp, http-answer-one-path-with-an-error, http-test-a-wait-with-a-fake-clock, imap-check-the-flags-an-app-left-from-an-agent, imap-check-the-flags-an-app-left-in-csharp, mqtt-check-an-app-published-a-reading-from-an-agent, mqtt-check-an-app-published-a-reading-in-csharp, smtp-check-an-app-sent-the-right-mail-from-an-agent, smtp-check-an-app-sent-the-right-mail-in-csharp, smtp-fail-a-test-on-mail-to-another-domain-from-an-agent, smtp-fail-a-test-on-mail-to-another-domain-in-csharp, smtp-wait-for-mail-from-an-app-process, tftp-check-a-device-fetched-its-config-from-an-agent, tftp-check-a-device-fetched-its-config-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/02-working-servers/chapters/11-testing-an-app-against-a-stand-in`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
