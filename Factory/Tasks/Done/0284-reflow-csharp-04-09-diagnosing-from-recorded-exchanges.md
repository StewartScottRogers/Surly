# Reflow the C# of part 4, diagnosing from recorded exchanges, for readability (5 recipes)
key: reflow-csharp-04-09-diagnosing-from-recorded-exchanges
kind: reflow
recipes: [ftp-find-what-an-upload-left-from-an-agent, http-find-a-slow-path-from-an-agent, http-find-the-malformed-request-from-an-agent, http-see-what-went-through-a-proxy-from-an-agent, http-tell-a-client-bug-from-a-fault-from-an-agent]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 06:21 lane-2: started as author
- 2026-12-07 lane-2: rewrote the 5 C# programs under human-readable-csharp. Domain names (scenario for which, workingFolder, serverId, ftpUrl/httpUrl, uploadPlan, jobExitCode, missingCount, startTimeByExchange/endTimeByExchange, heldRequests, boundUrls/appHost/otherHost/otherHostUrl/proxyUrl, appRequests, faultRules, requestedPaths, faultEventByExchangeId); booleans as questions (shouldFailEarly, shouldShareOneConnection, didEverythingLand, isSameAsLocal, hasRecordEnded, isAnswerHead, hasVia, isTunnelEstablished, didSucceed, wasFaultApplied); the shared StartHost(command, rootVariable) helper as in chapters 02-12 and 04-08; short single-purpose local functions (RunTheUploadJob, ListTheTargetFolders, CountMissingFiles, PrintWrittenFiles, WarmUpTheTransferEngine, RunTheTests, WaitForEveryExchangeToEnd, TimeEachExchange, DescribeDuration for Range, RunClient, AnsweredRequestsIn, MalformedHeaderLinesOf, UserAgentOf, ProxiedRequestsIn, PrintWhatWentThroughTheProxy, PrintWhatTheOtherHostReceived, FetchAsTheClient, JudgeEveryFailedExchange, VerdictOn, PrintRemainingFaults); records PlannedUpload, TimedExchange, ClientRequest, AnsweredRequest, HeaderLine (IsWellFormed, the token rule), RequestLine and ProxiedRequest in place of tuples and inline parsing; the Stopwatch-in-for waits rewritten as while loops with the same order of calls and the same 10 s bound; the open-exchange sum-switch as two counts; nested ternaries (proxy host names, verdicts) as guard clauses. Kept exactly: a proxy request with no answer still counts as a target and is not printed; bug-or-fault reads the request line before skipping a 200, as before. No name recipe.adoc cites changed (the prose names only MCP tools and their fields), so no recipe.adoc changed. `#:package` lines, MCP tool names and argument keys, curl words, file names, copyright lines and recipe.yml unchanged; no MSTest in these programs. Gates: lint.py 5 keys 0 findings; verify.py -j 3 (pins .rel/p29, win-x64, log .rel/verify-0284.log) all 5 `verified`; build.py --only each of the 5 keys clean. Default taken: the reflow reviewer is the runner's separate run, as in tasks 0248-0283, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-07 06:25 lane-2: verify 5 recipes: 5 verified
- 2026-12-07 06:25 lane-2: reflow review of 5 recipes: a separate reviewer run started
- 2026-12-07 06:27 lane-2: reflow review written; the reviewer changed 2 recipe(s)
- 2026-12-07 06:27 lane-2: verify 5 recipes: 5 verified
- 2026-12-07 06:27 lane-2: gates passed; done
