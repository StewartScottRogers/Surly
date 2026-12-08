# Name the Task-returning local functions of part 3, managing accounts, with the Async suffix (12 recipes)
key: reflow-async-names-03-06-managing-accounts
kind: reflow
recipes: [http-check-logins-against-ldap-from-an-agent, http-check-logins-against-ldap-in-csharp, http-find-who-failed-to-log-in-from-an-agent, http-rotate-a-fixed-bearer-token-from-an-agent, http-rotate-a-fixed-bearer-token-in-csharp, http-rotate-a-password-in-process, http-tell-clients-apart-by-account-from-an-agent, http-tell-clients-apart-by-account-in-csharp, mqtt-grant-topics-to-a-group-from-an-agent, mqtt-grant-topics-to-a-group-in-csharp, surl-share-one-account-file-from-an-agent, surl-share-one-account-file-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/03-secure-servers/chapters/06-managing-accounts`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
