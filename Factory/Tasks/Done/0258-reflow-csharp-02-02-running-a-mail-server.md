# Reflow the C# of part 2, running a mail server, for readability (6 recipes)
key: reflow-csharp-02-02-running-a-mail-server
kind: reflow
recipes: [smtp-keep-mail-across-restarts-from-an-agent, smtp-keep-mail-across-restarts-in-csharp, smtp-send-mail-with-an-attachment-from-an-agent, smtp-send-mail-with-an-attachment-in-csharp, smtp-send-to-several-recipients-from-an-agent, smtp-send-to-several-recipients-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/02-running-a-mail-server`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 18:02 lane-1: started as author
- 2026-12-06 lane-1 (author): rewrote the six programs (`keep-mail.cs` x2, `send-report.cs` x2, `send-notice.cs` x2) under human-readable-csharp: domain names (`caseName`, `workingFolder`, `stateFolder`, `dataFolder`, `serverId`, `smtpUrl`), booleans as questions (`shouldKeepMail`, `hasArrived`, `isInUse`, `isTheReport`), explicit types, each case of the two keep-mail programs as a named method (`ShowFilesWhileRunningAndAfterAsync`, `TrySecondServerOnTheFolderAsync`, `FollowSeenFlagAcrossRestartAsync`, `RestartAndReportAsync`, ...), restarted servers as new named locals instead of reassigned ones, a `MailServer` record (id, SMTP and IMAP URLs) in keep-mail-from-an-agent replacing the reassigned tuple, a `RecipientPlan` record in both send-notice programs (recipients, last mailbox to be filled as `string?` instead of "", whether refused recipients are allowed), a `DeliveryWait` record for the agent's event loop, a `MimePart` record and `SplitIntoParts`/`ParsePart` with one-operation-per-line LINQ in both send-report programs, `ReadConversationAsync` as a LINQ chain instead of nested loops, no ternaries inside interpolations. The C# send-notice keeps one `CurlClient` alive for the whole run as before. `recipe.adoc`: none changed; every identifier the prose names (`server.Mail...`, API types, MCP tools) is unchanged. recipe.yml untouched; no `#:package` or copyright line changed. Gates (pins p28: Surl v0.1.16, Curl v0.4.0-preview.13, win-x64; 76 GB free before verify): lint 0 findings; verify all six `verified`; build --only each key clean. The three from-an-agent `mcp.json` files show as modified by line endings only, rewritten by build.py; left as they are. Fresh reviewer: left to the runner (Acceptance box 5 stays open until it accepts). No default taken. Nothing staged or committed.
- 2026-12-06 18:10 lane-1: verify 6 recipes: 6 verified
- 2026-12-06 18:10 lane-1: reflow review of 6 recipes: a separate reviewer run started
- 2026-12-06 18:14 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-06 18:15 lane-1: verify 6 recipes: 6 verified
- 2026-12-06 18:15 lane-1: gates passed; done
