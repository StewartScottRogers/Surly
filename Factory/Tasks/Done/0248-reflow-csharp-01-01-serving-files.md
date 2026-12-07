# Reflow the C# of part 1, serving files, for readability (4 recipes)
key: reflow-csharp-01-01-serving-files
kind: reflow
recipes: [http-fetch-a-file-with-an-awkward-name-from-an-agent, http-fetch-a-file-with-an-awkward-name-in-csharp, http-serve-a-small-website-from-an-agent, http-serve-a-small-website-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/01-serving-files`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 15:06 lane-1: started as author
- 2026-12-06 lane-1: rewrote the four C# programs under human-readable-csharp: domain names (howToBuildUrl, fileNames, serverUrl, unservedFileCount, wrongFileCount, wasAnyToolError), short single-purpose static local functions (StartHostAsync, StartServerWithAwkwardNamesAsync, StartSiteAsync, BuildUrl/BuildUrlAsync, FetchAndReportAsync, FetchAndCheckAsync, ReportAnswer, ReadBodyTextAsync, ReadBodyAsync, FindContentType, ReadJsonAnswer), guard clause for the transfer failure, one-operation-per-line LINQ for Content-Type, a SiteFile record in place of the tuple array, explicit types (SurlServer, Uri BoundUrl, int StatusCode, confirmed in the pinned sources .rel/p28/src). `#:package` lines, API and MCP tool names, arguments, file names, copyright lines and recipe.yml unchanged. recipe.adoc: no change needed, it names none of the programs' own variables or methods. Gates: lint.py 0 findings; verify.py (pins p28, win-x64) all four `verified`; build.py --only the four keys clean. Default taken: the reflow reviewer is the runner's separate run (factory.py reflow_review_lane), so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-06 15:11 lane-1: verify 4 recipes: 4 verified
- 2026-12-06 15:11 lane-1: reflow review of 4 recipes: a separate reviewer run started
- 2026-12-06 15:13 lane-1: reflow review written; the reviewer changed 2 recipe(s)
- 2026-12-06 15:13 lane-1: verify 4 recipes: 4 verified
- 2026-12-06 15:13 lane-1: gates passed; done
