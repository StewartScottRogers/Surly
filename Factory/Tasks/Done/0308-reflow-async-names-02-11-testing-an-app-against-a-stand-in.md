# Name the Task-returning local functions of part 2, testing an app against a stand in, with the Async suffix (17 recipes)
key: reflow-async-names-02-11-testing-an-app-against-a-stand-in
kind: reflow
recipes: [ftp-check-an-app-cleaned-up-from-an-agent, ftp-check-an-app-cleaned-up-in-csharp, ftp-check-an-app-uploaded-the-right-file-from-an-agent, ftp-check-an-app-uploaded-the-right-file-in-csharp, http-answer-one-path-with-an-error, http-test-a-wait-with-a-fake-clock, imap-check-the-flags-an-app-left-from-an-agent, imap-check-the-flags-an-app-left-in-csharp, mqtt-check-an-app-published-a-reading-from-an-agent, mqtt-check-an-app-published-a-reading-in-csharp, smtp-check-an-app-sent-the-right-mail-from-an-agent, smtp-check-an-app-sent-the-right-mail-in-csharp, smtp-fail-a-test-on-mail-to-another-domain-from-an-agent, smtp-fail-a-test-on-mail-to-another-domain-in-csharp, smtp-wait-for-mail-from-an-app-process, tftp-check-a-device-fetched-its-config-from-an-agent, tftp-check-a-device-fetched-its-config-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/02-working-servers/chapters/11-testing-an-app-against-a-stand-in`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 20:44 lane-2: started as author
- 2026-12-07 21:20 lane-2 (author): renamed every Task/ValueTask-returning local function of the 17 programs to end in `Async` (for example `StartHost`→`StartHostAsync`, `RunCurl`→`RunCurlAsync`, `Check`→`CheckAsync`, `Send`→`SendAsync`, `Imap`→`ImapAsync`), with every call and the two program header comments that name them; `DisposeAsync` in `wait.cs` already ended in Async. The `Delivered-To` header strings in the two smtp check-reset-mail programs were kept as they were (a first pass caught them; reverted before any gate). Diff is 302 lines out, 302 in, rename only; no `recipe.yml` touched. `recipe.adoc` changed in four places only: `UploadAsync`/`CleanupAsync` (ftp-check-an-app-cleaned-up-in-csharp), `ExportAsync` (ftp-check-an-app-uploaded-the-right-file-in-csharp), `SendAsync` (smtp-check-an-app-sent-the-right-mail-in-csharp, smtp-fail-a-test-on-mail-to-another-domain-in-csharp). Gates against `.rel/p31` (Surl v0.1.18, Curl v0.4.0-preview.15), Windows: `lint.py <keys>` 0 findings; `verify.py -j 4 <keys>` 17 of 17 verified (`.rel/verify-0308.log`); `build.py --only` each key rendered (`.rel/build-0308.log`). Free memory 71.5 GB before verify. Fresh reviewer: `Factory/Reviews/reflow-async-names-02-11-testing-an-app-against-a-stand-in.md`, verdict accept, no files changed. The build rewrote the agent recipes' `mcp.json` with Windows line endings; `git diff` shows no content change. No default taken. Nothing staged or committed.
- 2026-12-07 21:01 lane-2: verify 17 recipes: 17 verified
- 2026-12-07 21:01 lane-2: reflow review of 17 recipes: a separate reviewer run started
- 2026-12-07 21:03 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 21:03 lane-2: gates passed; done
