# Reflow the C# of part 3, logging in to mail, for readability (8 recipes)
key: reflow-csharp-03-07-logging-in-to-mail
kind: reflow
recipes: [imap-keep-a-mailbox-off-smtp-from-an-agent, imap-keep-a-mailbox-off-smtp-in-csharp, imap-log-in-with-an-oauth-token-from-an-agent, imap-log-in-with-an-oauth-token-in-csharp, pop3-log-in-with-apop-from-an-agent, pop3-log-in-with-apop-in-csharp, smtp-log-in-with-cram-md5-from-an-agent, smtp-log-in-with-cram-md5-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/07-logging-in-to-mail`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 03:54 lane-2: started as author
- 2026-12-07 lane-2 (author): rewrote the eight programs (`keep-off-smtp.cs` x2, `oauth-token.cs` x2, `apop.cs` x2, `log-in.cs` x2) under human-readable-csharp: `caseName` for the old `mode`/`which`, booleans as questions (`shouldInsistOnPlain`, `isApopAlone`, `doesGreetingEndInTimestamp`, `isPasswordOnTheWire`, `haveAllEnded`), explicit types (`SurlServer`, `List<long>`, `HashSet<long?>`, `IReadOnlyList<SurlMailboxInfo>`), the top level cut into named steps (`SendTheViewerOneMessageAsync`, `ShowTheSmtpRefusalsAsync`, `CheckTheDigestOnTheWire`, `LogInByHandWhateverIsOfferedAsync`, `ShowWhatTheServerJudged` and the like), helpers renamed to say what they do (`Try` -> `AttemptAsync`, `Fetch` -> `FetchAsync`, `Raw` -> `AuthenticateByHandAsync`, `Talk` -> `TalkAsync`, `Curl`/`Exit` -> `RunCurlAsync`/`RunCurlForExitCodeAsync`, `AllEndedAsync` -> `WaitForEveryExchangeToEndAsync`), the four agent programs on the `StartHostAsync` helper the earlier reflows use, polling loops as `while` with a guard, one-operation-per-line LINQ. Output strings, case arguments, the order of every request and exit codes unchanged. No `recipe.adoc` names a renamed identifier, so none changed; `recipe.yml` untouched. Gates (pins p29: Surl v0.1.17, Curl v0.4.0-preview.13, win-x64): lint 0 findings; verify 8 of 8 `verified` (the first run of imap-keep-a-mailbox-off-smtp-in-csharp failed to compile, `ExchangeEndedEvent.ExchangeId` is `long?`; fixed with `HashSet<long?>`, then verified); build --only all eight clean. The fresh reviewer is the runner's to start, so that half of the gates box is left unticked. No default taken. Nothing staged or committed.
- 2026-12-07 04:07 lane-2: verify 8 recipes: 8 verified
- 2026-12-07 04:07 lane-2: reflow review of 8 recipes: a separate reviewer run started
- 2026-12-07 04:11 lane-2: reflow review written; the reviewer changed 3 recipe(s)
- 2026-12-07 04:13 lane-2: verify 8 recipes: 8 verified
- 2026-12-07 04:13 lane-2: gates passed; done
