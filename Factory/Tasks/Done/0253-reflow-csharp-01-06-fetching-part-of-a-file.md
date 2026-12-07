# Reflow the C# of part 1, fetching part of a file, for readability (8 recipes)
key: reflow-csharp-01-06-fetching-part-of-a-file
kind: reflow
recipes: [ftp-resume-an-interrupted-download-from-an-agent, ftp-resume-an-interrupted-download-in-csharp, http-download-a-byte-range-from-an-agent, http-download-a-byte-range-in-csharp, http-resume-an-interrupted-download-from-an-agent, http-resume-an-interrupted-download-in-csharp, http-resume-only-if-unchanged-from-an-agent, http-resume-only-if-unchanged-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/06-fetching-part-of-a-file`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 16:49 lane-2: started as author
- 2026-12-06 lane-2: rewrote the 8 C# programs under human-readable-csharp: StartHostAsync(command, rootVariable, rootFolder) and ReadJsonAnswer(result) as in the earlier reflowed chapters; domain names (scenario, workingFolder, serverId, serverUrl, fileUrl, partialFilePath, lengthOnDisk, restartOffset, localCopy, requestedRange, version1/version2); booleans as questions (isIdentical, isToolError, isTheSliceAskedFor, isTheMissingPart, isAlreadyComplete, shouldSendRestart, shouldStartOver, hasEveryExchangeEnded); records in place of tuples (CurlOutcome, DownloadAnswer, HttpAnswer, TransferAnswer); one static local function per step (PreparePartialCopy, ChooseRestartOffset, DownloadAsync, SaveAsync, BuildResumeHeadersAsync, CompareDateWithETagAsync, WaitForRecordAsync with the same 100 ms / 10 s / two-answers-agree polling and after_exchange_id 0, WaitForEveryExchangeToEndAsync); DescribeComparison and NameVersion in place of nested ternaries; guard clauses in place of if/else chains. `#:package` lines, copyright lines, Surl/Curl API and MCP tool and JSON names, arguments, file names, output and exit codes, recipe.yml unchanged; MSTest not used. recipe.adoc: no change needed, the prose names no identifier of the programs' own except `server` (kept). mcp.json files changed only by build.py regenerating them. Gates: lint.py on the 8 keys 0 findings; verify.py --no-write (pins .rel/p28, win-x64) all 8 `verified`; build.py --only each of the 8 keys clean. Default taken: the reflow reviewer is the runner's separate run (factory.py reflow_review_lane), as for 0248 to 0252, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-06 16:57 lane-2: verify 8 recipes: 8 verified
- 2026-12-06 16:57 lane-2: reflow review of 8 recipes: a separate reviewer run started
- 2026-12-06 17:02 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-06 17:03 lane-2: verify 8 recipes: 8 verified
- 2026-12-06 17:03 lane-2: gates passed; done
