# Reflow the C# of part 3, serving over ssh, for readability (5 recipes)
key: reflow-csharp-03-03-serving-over-ssh
kind: reflow
recipes: [sftp-find-why-a-key-login-failed-from-an-agent, sftp-give-each-user-their-key-from-an-agent, sftp-give-each-user-their-key-in-csharp, sftp-list-and-make-folders-from-an-agent, sftp-list-and-make-folders-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/03-serving-over-ssh`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 02:37 lane-2: started as author
- 2026-12-07 lane-2: rewrote the 5 C# programs under human-readable-csharp, in the style of the earlier reflowed chapters: StartHostAsync(command, rootVariable, rootFolder) and ReadJsonAnswer(result) in the three MCP programs; domain names (scenario, workingFolder, serverId, fileUrl, keyFile, quoteCommand, listedNames, errorMessage); booleans as questions (shouldTakePasswordsOnly, wasControlAccepted, wasJobKeyRefused, isKnownUser, wasKeyLoginJudged, areRecordsTheSame, hasRefusedLogins, wasFetched, shouldListDirectories, shouldAllowUploads); find-why-a-key-login-failed: one static method per scenario, DeployJob.RunAsync for Job (its unused return value dropped) and LoginRecords.ReadAsync for Record, the for(;;) poll rewritten as a while loop with the same 100 ms / 15 s deadline and exchange_ended test, the nested ternary in the record text split into DescribeLogins/DescribeJudgement; give-each-user-their-key (both): LogInAsync / FetchAsUserAsync and ShowLoginsPerUser(Async), one case per line pair, Count(...) > 0 as Any(...); list-and-make-folders (both): StartServerAsync, RunCurlAsync with a StartedServer record in place of the (id, url) tuple, ShowStoredFilesAsync; ListFolderAsync, BuildListingRequest and ReadNames in the C# one. `#:package` lines, copyright lines, API and MCP tool names, JSON names, arguments, file names, recipe.yml unchanged; MSTest not used. recipe.adoc: one edit, sftp-list-and-make-folders-in-csharp, where the prose named `Start` and `Run`, now `StartServerAsync` and `ListFolderAsync`; nowhere else. Gates: lint.py on the 5 keys 0 findings; verify.py --no-write -j 2 (pins .rel/p29, win-x64, 84 GB free before) all 5 `verified`; build.py --only each of the 5 keys clean. Default taken: the reflow reviewer is the runner's separate run (factory reflow review lane), as for 0248, 0249 and 0252, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-07 02:45 lane-2: verify 5 recipes: 5 verified
- 2026-12-07 02:46 lane-2: reflow review of 5 recipes: a separate reviewer run started
- 2026-12-07 02:48 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 02:48 lane-2: gates passed; done
