# Reflow the C# of part 2, one server many protocols, for readability (2 recipes)
key: reflow-csharp-02-03-one-server-many-protocols
kind: reflow
recipes: [http-serve-one-folder-every-way-from-an-agent, http-serve-one-folder-every-way-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/03-one-server-many-protocols`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 18:15 lane-2: started as author
- 2026-12-06 lane-2: rewrote both C# programs under human-readable-csharp. in-csharp: booleans as questions (shouldAllowAnonymous, shouldReplaceTheFile, isTheServedBytes, isADictReplyHoldingThem, isWebSocket), domain names (servedBytes, dictDefinition, pathsInListenOrder, boundUrl, fileUrl, receivedBytes), one listen URL per line, explicit SurlServer and Uri types, the nested ternary verdict replaced by DescribeWhatArrived with guard returns, static local functions FetchAndReportAsync, AsDictDefinition, FetchAsync, ReceiveFirstMessageAsync; the variable `server` kept because recipe.adoc names `server.Files`. from-an-agent: `which` renamed scenario with shouldOnlyPrintTheLog and shouldAllowAnonymous, StartHostAsync (as in the reflowed part 1 agent recipes), StartSixWayServerAsync, PrintLogLines, ReadStoredFileAsync, FetchAndReportAsync with a guard for the failure, CompareWithStore in place of the nested ternary, ReadJsonAnswer, one-operation-per-line LINQ for the listen and bound URLs, the 230-character line split. `#:package` lines, API and MCP tool names, arguments, file names, copyright lines and recipe.yml unchanged. recipe.adoc: no change needed (it names `server.Files`, kept, and none of the renamed locals). Gates: lint.py 0 findings; verify.py (pins p28, win-x64) both `verified`; build.py --only both keys clean. mcp.json shows as modified only by line endings from the build. Default taken: the reflow reviewer is the runner's separate run (factory.py reflow_review_lane), as in task 0248, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-06 18:18 lane-2: verify 2 recipes: 2 verified
- 2026-12-06 18:18 lane-2: reflow review of 2 recipes: a separate reviewer run started
- 2026-12-06 18:19 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-06 18:19 lane-2: gates passed; done
