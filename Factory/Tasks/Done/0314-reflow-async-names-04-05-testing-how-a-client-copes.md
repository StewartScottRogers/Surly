# Name the Task-returning local functions of part 4, testing how a client copes, with the Async suffix (17 recipes)
key: reflow-async-names-04-05-testing-how-a-client-copes
kind: reflow
recipes: [ftp-run-out-of-space-on-upload-from-an-agent, ftp-run-out-of-space-on-upload-in-csharp, http-cut-a-download-off-halfway-from-an-agent, http-cut-a-download-off-halfway-in-csharp, http-fault-until-a-client-retries-from-an-agent, http-recover-from-a-dropped-connection-from-an-agent, http-recover-from-a-dropped-connection-in-csharp, http-retry-through-a-busy-server-from-an-agent, http-retry-through-a-busy-server-in-csharp, http-slow-down-one-path-from-an-agent, http-slow-down-one-path-in-csharp, imap-fail-one-command-from-an-agent, imap-fail-one-command-in-csharp, sftp-refuse-the-first-login-from-an-agent, sftp-refuse-the-first-login-in-csharp, smtp-answer-try-later-from-an-agent, smtp-answer-try-later-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/05-testing-how-a-client-copes`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 21:56 lane-2: started as author
- 2026-12-07 lane-2 (author): renamed 81 Task-returning local functions to the Async suffix in 17 programs, declarations and unqualified calls only (262 lines; e.g. StartHost to StartHostAsync, Fetch to FetchAsync, FetchAs to FetchAsAsync, RunTheTest to RunTheTestAsync and its nested local functions); no qualified (Surl, Curl, .NET, MCP SDK) call renamed, no bare mention or comment left. No recipe.adoc names a local function, so none changed; recipe.yml unchanged. mcp.json in the nine from-an-agent recipes shows only a CRLF line-ending difference written by verify, no content change. Gates: lint.py 0 findings; verify.py all 17 verified (.rel/verify-0314.log); build.py --only all 17 keys exit 0 (.rel/build-0314.log). The fourth Acceptance box is left for the runner's fresh reviewer. No defaults taken. Nothing staged or committed.
- 2026-12-07 22:09 lane-2: verify 17 recipes: 17 verified
- 2026-12-07 22:09 lane-2: reflow review of 17 recipes: a separate reviewer run started
- 2026-12-07 22:11 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 22:14 lane-2: verify 17 recipes: 17 verified
- 2026-12-07 22:14 lane-2: gates passed; done
