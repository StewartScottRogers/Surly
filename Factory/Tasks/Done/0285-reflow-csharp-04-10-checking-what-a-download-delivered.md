# Reflow the C# of part 4, checking what a download delivered, for readability (4 recipes)
key: reflow-csharp-04-10-checking-what-a-download-delivered
kind: reflow
recipes: [http-download-in-parallel-segments-from-an-agent, http-download-in-parallel-segments-in-csharp, http-verify-a-download-checksum-from-an-agent, http-verify-a-download-checksum-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/10-checking-what-a-download-delivered`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 06:27 lane-1: started as author
- 2026-12-07 lane-1: done as author. Rewrote the four programs under human-readable-csharp: named scenario/serverId/fileUrl/startedServer, booleans as questions (isIdentical, isServerSlow, isTruncated, isBase64), helper methods (StartHost, FetchSegmentsWithOneCurlCall, FetchSegmentsWithATransferEach, FetchSegment, WaitForTheRangesTheServerReceived, MostConnectionsOpenAtOnce, FetchAgainAfterTheServedFileChanges, FetchAFileTheServerDoesNotHave, SaveWhileHashing, BytesOf), exit codes as named constants (RefusedByDigest 1, RefusedByStatus 22), switch statements as switch expressions, for-loop polling as while loops. Output and exit codes unchanged; no recipe.adoc named a renamed identifier, so none changed. Gates: lint.py 0 findings; verify.py all four `verified` (.rel/verify-0285.log, pins .rel/p29); build.py --only each key rendered. Fresh reviewer: accept with fixes (one whitespace fix, re-verified), Factory/Reviews/reflow-csharp-04-10-checking-what-a-download-delivered.md. Free memory 85 GB before verify. No defaults taken. Nothing staged or committed.
- 2026-12-07 06:32 lane-1: verify 4 recipes: 4 verified
- 2026-12-07 06:32 lane-1: reflow review of 4 recipes: a separate reviewer run started
- 2026-12-07 06:34 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 06:34 lane-1: verify 4 recipes: 4 verified
- 2026-12-07 06:34 lane-1: gates passed; done
