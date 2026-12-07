# Reflow the C# of part 1, fetching over the simpler protocols, for readability (18 recipes)
key: reflow-csharp-01-02-fetching-over-the-simpler-protocols
kind: reflow
recipes: [dict-match-words-by-prefix-from-an-agent, dict-match-words-by-prefix-in-csharp, ftp-choose-how-curl-walks-folders-from-an-agent, ftp-choose-how-curl-walks-folders-in-csharp, ftp-choose-passive-or-active-mode-from-an-agent, ftp-choose-passive-or-active-mode-in-csharp, ftp-read-a-files-size-and-date-from-an-agent, ftp-read-a-files-size-and-date-in-csharp, gopher-walk-menus-into-subfolders-from-an-agent, gopher-walk-menus-into-subfolders-in-csharp, telnet-hold-a-line-session-from-an-agent, telnet-hold-a-line-session-in-csharp, tftp-choose-a-block-size-from-an-agent, tftp-choose-a-block-size-in-csharp, ws-list-a-folder-over-websocket-from-an-agent, ws-list-a-folder-over-websocket-in-csharp, ws-receive-a-large-file-in-frames-from-an-agent, ws-receive-a-large-file-in-frames-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/02-fetching-over-the-simpler-protocols`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 15:13 lane-2: started as author
- 2026-12-06 lane-2: rewrote the 18 C# programs under human-readable-csharp: domain names (scenario, workingFolder, serverUrl, serverLog, fileImage, originalsByName, pickedWord, exchangeCountBefore), booleans as questions (shouldAllowAnonymous, isCopyCurrent, hasEveryExchangeEnded, isSettled, wasToolError), explicit types where the right side hides them, guard clauses in place of if/else, short static local functions (StartHostAsync, ReadJsonAnswer, ReadSettledRecordAsync, EndsWithReply, WaitForEveryExchangeToEndAsync, ListPathCommands, ListDataCommands, Describe, DecodeDatagram and others), small classes where several calls share state (FolderWalk, ModeFetcher, RemoteFolder, GopherBrowser) and records for tuple results (RemoteFileFacts, SessionTranscript), one-operation-per-line LINQ, `for` loops with hidden conditions turned into while loops with named booleans. `#:package` lines, Surl/Curl API and MCP tool names, arguments, file names, copyright lines, MSTest (none used) and recipe.yml unchanged; output formats kept byte for byte. recipe.adoc: no change needed, it names none of the programs' own variables or methods. Gates: lint.py on the 18 keys 0 findings; verify.py --no-write (pins .rel/p28, win-x64) all 18 `verified` (run with --no-write because an author lane must not write verified.yml; the runner's gate writes it); build.py --only each of the 18 keys clean. Default taken: the reflow reviewer is the runner's separate run (factory.py reflow_review_lane), as for 0248, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-06 15:27 lane-2: verify 18 recipes: 18 verified
- 2026-12-06 15:27 lane-2: reflow review of 18 recipes: a separate reviewer run started
- 2026-12-06 15:36 lane-2: reflow review written; the reviewer changed 3 recipe(s)
- 2026-12-06 15:38 lane-2: verify 18 recipes: 18 verified
- 2026-12-06 15:38 lane-2: gates passed; done
