# Name the Task-returning local functions of part 6, standing up a test environment, with the Async suffix (15 recipes)
key: reflow-async-names-06-02-standing-up-a-test-environment
kind: reflow
recipes: [http-wait-for-an-apps-background-work, smtp-wait-for-an-apps-mail, surl-add-an-account-per-test, surl-build-an-environment-from-a-spec, surl-clean-up-leftover-servers, surl-give-each-task-its-own-account, surl-hand-bound-ports-to-the-app-from-an-agent, surl-hand-bound-ports-to-the-app-in-csharp, surl-host-a-whole-environment-in-process, surl-run-a-fixture-from-a-config-file-from-an-agent, surl-run-a-fixture-from-a-config-file-in-csharp, surl-run-beside-a-web-application-factory, surl-share-one-server-across-a-test-class, surl-stand-up-mail-files-and-messages-from-an-agent, surl-stand-up-mail-files-and-messages-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/02-standing-up-a-test-environment`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 00:12 lane-1: started as author
- 2026-12-08 lane-1 (author): renamed 81 Task/ValueTask-returning local functions and methods to end in Async across the 15 programs (236 lines in *.cs: declarations, calls, the `SendReceiptAsync` call inside `Task.Run`, and the `MailAWelcomeAsync`/`PassOnTheRatesAsync` method groups given to `MapPost`/`MapGet`). Common-word names (`Curl`, `Surl`, `Send`, `Fetch`, `Text`, `Imap`) were renamed only where declared or called, so `using System.Text`, `stored.Text`, Curl.Api names and MCP tool names are untouched. recipe.adoc: only surl-hand-bound-ports-to-the-app-in-csharp named a renamed function (`RunApp` to `RunAppAsync`); recipe.yml untouched. mcp.json shows CRLF churn from verify only, no content change. Gates against pins .rel/p31 (UseAppHost=false, as in 0265): `lint.py <15 keys>` 0 findings; `verify.py <15 keys>` 15/15 verified (.rel/verify-0327.log); `build.py --only` each of the 15 clean. Fresh reviewer: Factory/Reviews/reflow-async-names-06-02-standing-up-a-test-environment.md, verdict accept, no fixes. Default taken: the three test methods in surl-share-one-server-across-a-test-class (`Upload_adds_one_report`, `Signup_sends_one_mail`, `Starts_from_the_seeded_state`) keep their names, since they stand for MSTest test methods named as behaviour sentences and the runner prints them through `nameof`, so renaming them would change the output recipe.yml expects; decision-pending, appended to Decisions-Inbox. Nothing staged or committed.
- 2026-12-08 00:21 lane-1: verify 15 recipes: 15 verified
- 2026-12-08 00:21 lane-1: reflow review of 15 recipes: a separate reviewer run started
- 2026-12-08 00:22 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 00:22 lane-1: gates passed; done
