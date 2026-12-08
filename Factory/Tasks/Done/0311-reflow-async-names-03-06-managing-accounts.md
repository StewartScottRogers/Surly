# Name the Task-returning local functions of part 3, managing accounts, with the Async suffix (12 recipes)
key: reflow-async-names-03-06-managing-accounts
kind: reflow
recipes: [http-check-logins-against-ldap-from-an-agent, http-check-logins-against-ldap-in-csharp, http-find-who-failed-to-log-in-from-an-agent, http-rotate-a-fixed-bearer-token-from-an-agent, http-rotate-a-fixed-bearer-token-in-csharp, http-rotate-a-password-in-process, http-tell-clients-apart-by-account-from-an-agent, http-tell-clients-apart-by-account-in-csharp, mqtt-grant-topics-to-a-group-from-an-agent, mqtt-grant-topics-to-a-group-in-csharp, surl-share-one-account-file-from-an-agent, surl-share-one-account-file-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/03-secure-servers/chapters/06-managing-accounts`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 21:31 lane-1: started as author
- 2026-12-07 22:05 lane-1 (author): renamed every Task-returning local function of the 12 programs to end in `Async`, with every call and method-group use (64 declarations; for example `StartHost`→`StartHostAsync`, `StartServer`→`StartServerAsync`, `FetchReport`→`FetchReportAsync`, `Get`→`GetAsync`, `Kept`→`KeptAsync`, `Publish`→`PublishAsync`, `Read`→`ReadAsync`, `Try`→`TryAsync`, and in surl-share-one-account-file-in-csharp the nested `FetchOverHttps`/`FetchOverFtps`/`ListMailboxesOverImaps`/`PublishOverMqtts`/`WaitForRetainedLamp` and the non-async `Task<CurlResponse> Send`→`SendAsync`). Renames matched only the bare name not preceded by `.` or a word character, so `client.SendAsync`, `AddEntriesAsync` on the directory and every Surl, Curl and MCP SDK name were untouched; every match was checked to be code, none in a string or comment. No ValueTask helpers. Diff 237 lines out, 237 in, all renames; no `recipe.yml` changed. `recipe.adoc` changed in one place: http-rotate-a-fixed-bearer-token-in-csharp names `GetAsync` ("The client is `GetAsync`"); the other mentions of `Get`/`Read` in prose are `HttpMethod.Get` and plain English. Gates against `.rel/p31` (Surl v0.1.18, Curl v0.4.0-preview.15) on Windows, 71.9 GB free before verify, `-j 3`: `lint.py <keys>` 0 findings; `verify.py <keys>` 12 of 12 verified; `build.py --only` with all 12 keys rendered. Fresh reviewer: `Factory/Reviews/reflow-async-names-03-06-managing-accounts.md`, verdict accept, no files changed. The build rewrote the agent recipes' `mcp.json` with Windows line endings, with no content change. The untracked `verified.yml` files in this chapter are verify's output. No default taken. Nothing staged or committed.
- 2026-12-07 21:41 lane-1: verify 12 recipes: 12 verified
- 2026-12-07 21:41 lane-1: reflow review of 12 recipes: a separate reviewer run started
- 2026-12-07 21:43 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 21:43 lane-1: gates passed; done
