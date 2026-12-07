# Reflow the C# of part 2, managing files over ftp, for readability (10 recipes)
key: reflow-csharp-02-07-managing-files-over-ftp
kind: reflow
recipes: [ftp-append-to-a-file-from-an-agent, ftp-append-to-a-file-in-csharp, ftp-create-folders-while-uploading-from-an-agent, ftp-create-folders-while-uploading-in-csharp, ftp-make-and-remove-folders-from-an-agent, ftp-make-and-remove-folders-in-csharp, ftp-rename-and-delete-a-file-from-an-agent, ftp-rename-and-delete-a-file-in-csharp, ftp-resume-an-interrupted-upload-from-an-agent, ftp-resume-an-interrupted-upload-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/07-managing-files-over-ftp`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 19:30 lane-2: started as author
- 2026-12-06 lane-2 (author): rewrote the ten programs (`append-log.cs` x2, `make-folders.cs` x2, `folders.cs` x2, `rename-and-delete.cs` x2, `resume-upload.cs` x2) under human-readable-csharp: `which`/`here` became `scenario`/`workingFolder`; each scenario is a named method (`AppendTwoLinesAsync`, `EmptyAndRemoveReportsAsync`, `RenameOntoATakenNameAsync`, ...); the MCP programs share `StartHostAsync`, `StartFtpServerAsync` and `SurlOptionsFor` with named `should...` booleans; the scenario tables are switch expressions in static methods (`FoldersMadeFirstFor`, `CommandsTriedFor`, `PartialFileFor`); polling loops are `WaitFor...Async` over `Recorded...` readers with one-operation-per-line LINQ and named predicates (`IsUploadCommand`, `IsFolderReply`, `NameWithFolderSlash`); the store walk has a guard-style `AddUnlessEmpty`; rename-and-delete-in-csharp's `Send(ftp, bool replies)` became `ListFolderAsync(ftp)` returning the reply lines, so the bool flag is gone; resume-in-csharp's offset choice is `ChooseOffsetAsync`, and `Append = offset > 0` (the old `mode != "restart" &&` was always true when the offset was above 0). Output, arguments, file names, `#:package` lines and every Surl, Curl and MCP tool name unchanged. `recipe.adoc` of ftp-resume-an-interrupted-upload-in-csharp: `RemoteSize` -> `RemoteSizeAsync`, `Resume` -> `ResumeUploadAsync`; no other prose names a renamed identifier. recipe.yml untouched. Gates (pins p28: Surl v0.1.16, Curl v0.4.0-preview.13, win-x64, 82 GB free before verify, -j 3): lint 0 findings; verify all ten `verified` on the first run; build --only each key clean. The fresh reviewer run is the runner's step, so that box is left for it. No default taken. Nothing staged or committed.
- 2026-12-06 19:41 lane-2: verify 10 recipes: 10 verified
- 2026-12-06 19:41 lane-2: reflow review of 10 recipes: a separate reviewer run started
- 2026-12-06 19:44 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-06 19:44 lane-2: gates passed; done
