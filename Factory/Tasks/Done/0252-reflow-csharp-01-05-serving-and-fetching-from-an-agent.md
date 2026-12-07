# Reflow the C# of part 1, serving and fetching from an agent, for readability (18 recipes)
key: reflow-csharp-01-05-serving-and-fetching-from-an-agent
kind: reflow
recipes: [dict-look-up-a-word-from-an-agent, ftp-download-anonymously-from-an-agent, http-build-a-url-from-parts-from-an-agent, http-choose-the-http-version-from-an-agent, http-compare-the-transfer-and-curl-tools-from-an-agent, http-explain-a-405-from-an-agent, http-list-a-servers-files-from-an-agent, http-parse-a-url-before-fetching-from-an-agent, http-read-a-file-back-from-an-agent, http-run-curl-from-an-agent, http-see-what-the-client-sent-from-an-agent, http-serve-and-fetch-from-an-agent, http-stop-a-server-from-an-agent, surl-check-what-curl-supports-from-an-agent, surl-recover-from-a-refused-start-from-an-agent, surl-stop-every-server-from-an-agent, tftp-download-a-file-from-an-agent, ws-receive-a-file-from-an-agent]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/05-serving-and-fetching-from-an-agent`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 16:21 lane-1: started as author
- 2026-12-06 lane-1: rewrote the 18 C# programs under human-readable-csharp: StartHostAsync(command, rootVariable, rootFolder) and ReadJsonAnswer(result) as in the earlier reflowed chapters; domain names (scenario, workingFolder, serverId, serverUrl, dictPath, extendedProtocols, runningServers, receivedMessage and others); booleans as questions (shouldAllowAnonymous, areUploadsAllowed, isToolError, isSameBytes, canCurlFetch, canSurlServe, isOutputBase64); one static local function per scenario and per step (e.g. FetchFromStoppedServerAsync, RestartOnTheSameUrlAsync, ListPageByPageAsync, JudgeParsedUrl in place of a nested ternary, PrintOutcome, DescribeFix/ApplyFix, ReadSettledExchangesAsync in place of capturing RecordedAsync, with the same 100 ms / 10 s / two-answers-agree polling and after_exchange_id 0); guard clauses in place of if/else. `#:package` lines, copyright lines, MCP tool and JSON names, arguments, file names, exit codes, recipe.yml unchanged; MSTest not used. recipe.adoc: two edits, where the prose named the program's variables `id` and `url`, now `serverId` and `serverUrl` (http-see-what-the-client-sent-from-an-agent, http-stop-a-server-from-an-agent); nowhere else. mcp.json files changed only by build.py regenerating them. Gates: lint.py on the 18 keys 0 findings; verify.py --no-write (pins .rel/p28, win-x64) all 18 `verified`; build.py --only each of the 18 keys clean. Default taken: the reflow reviewer is the runner's separate run (factory.py reflow_review_lane), as for 0248 and 0249, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-06 16:35 lane-1: verify 18 recipes: 18 verified
- 2026-12-06 16:35 lane-1: reflow review of 18 recipes: a separate reviewer run started
- 2026-12-06 16:47 lane-1: reflow review written; the reviewer changed 4 recipe(s)
- 2026-12-06 16:49 lane-1: verify 18 recipes: 18 verified
- 2026-12-06 16:49 lane-1: gates passed; done
