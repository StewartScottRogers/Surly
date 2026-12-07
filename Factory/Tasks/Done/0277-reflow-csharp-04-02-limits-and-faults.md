# Reflow the C# of part 4, limits and faults, for readability (3 recipes)
key: reflow-csharp-04-02-limits-and-faults
kind: reflow
recipes: [http-inject-a-fault-from-an-agent, http-refuse-an-oversized-request-head-from-an-agent, http-refuse-an-oversized-request-head-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/02-limits-and-faults`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 04:31 lane-2: started as author
- 2026-12-07 lane-2: rewrote the 3 C# programs under human-readable-csharp. faults.cs: `which`→`scenario`, `here`→`workingFolder`, `server`/`url`→`serverId`/`serverUrl`; StartHostAsync and StartServerAsync as in the earlier reflowed chapters; static AddFaultAsync, RemoveFaultAsync (guard clause in place of the ternary), ListFaultsAsync, ShowAppliedFaultsAsync (the events case pulled out of the switch), FetchAsync (didCurlFail, and a guard for a non-200 status in place of the body ternary), ReadText; the repeated 503 rule as the constant ServiceUnavailableRule. Agent refuse-big-heads.cs: StartServerAsync(shouldKeepDefaultLimit), FetchWithCookieAsync, PrintAnswer with a guard in place of if/else, FindHeader as a one-operation-per-line LINQ chain, ReadWhatTheServerSentAsync (the for(;;) poll rewritten as a while loop with hasWholeStatusLine/isPastDeadline, same 100 ms and 10 s) and ReadSentBytesOfLastExchangeAsync, ReadJsonAnswer. C# refuse-big-heads.cs: CreateServerOptions(limit) with shouldKeepDefaultLimit, FindHeader, isServed, isErrorStatus. Output, exit codes, `#:package` lines, copyright lines, Surl/Curl API and MCP tool names, arguments, file names and recipe.yml unchanged; MSTest not used. recipe.adoc: no change needed (the prose names no variable or method of the programs; its "keeps its server_id and its bound_urls entry in two variables" still holds). Gates: lint.py on the 3 keys 0 findings; verify.py --no-write (pins .rel/p29, win-x64, 76.7 GB free before) all 3 `verified`; build.py --only each key clean. Default taken: the reflow reviewer is the runner's separate run (factory.py reflow_review_lane), as for 0248 to 0252, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-07 04:35 lane-2: verify 3 recipes: 3 verified
- 2026-12-07 04:35 lane-2: reflow review of 3 recipes: a separate reviewer run started
- 2026-12-07 04:38 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 04:38 lane-2: verify 3 recipes: 3 verified
- 2026-12-07 04:38 lane-2: gates passed; done
