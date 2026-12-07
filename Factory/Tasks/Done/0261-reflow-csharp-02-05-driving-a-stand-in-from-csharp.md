# Reflow the C# of part 2, driving a stand in from csharp, for readability (14 recipes)
key: reflow-csharp-02-05-driving-a-stand-in-from-csharp
kind: reflow
recipes: [ftp-list-and-upload-in-csharp, http-count-uploads-with-an-event-callback, http-list-a-folder-page-by-page-in-process, http-put-and-delete-files-in-process, http-reset-and-snapshot-in-process, http-seed-a-file-tree-for-a-test, http-wait-for-an-upload-in-process, imap-page-through-a-large-mailbox-in-process, imap-resync-after-a-restore-in-process, imap-seed-and-read-mail-in-process, mqtt-publish-a-retained-reading-in-process, smtp-catch-a-refused-seed, smtp-collect-delivered-mail-with-a-callback, surl-refuse-to-reset-a-real-directory]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/05-driving-a-stand-in-from-csharp`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 18:31 lane-2: started as author
- 2026-12-06 lane-2: rewrote all fourteen C# programs under human-readable-csharp. `which` renamed `scenario` where the program reads cases; server options built in static CreateServerOptions/SeedFiles methods; switch cases call one named method each (RunScenarioAsync, PageThroughLogsAsync, ShowClientPublishAsync and the like); local helpers renamed with Async suffixes and domain names (UploadAsync, ListFolderAsync, FetchAsync, PrintTreeAsync, SendImapAsync, DescribeRetainedAsync, PayloadOf, LastExchangeEndedSequence); booleans as questions (isNamesOnly, shouldCreateFolders, isLoosened, isUploadRefused, shouldTrustCache, isFilteredToSmtp, isInMemory); nested ternary in page-mailbox replaced by a switch expression; dense one-liners (catch blocks on one line, `if (...) await ...`, inline Allow-header join, `(await Get(..)).Status`, the reset STATUS line) split into named locals; `var` only beside `new`; seed-a-file-tree's tuple return became `record FetchResult(int StatusCode, string Body)`; resync's Sync split into SyncAsync, DropCache and FetchSubjectsFromAsync with the same from-UID rule; collect-deliveries' query built by a guard-clause CreateDeliveryQuery; `clean` (snapshot) and `afterName`/`Entries[^1].Name` kept because recipe.adoc names them. `#:package` lines, API names, arguments, file names, copyright lines and recipe.yml unchanged; no MSTest code in these recipes. recipe.adoc: http-wait-for-an-upload-in-process `Upload` -> `UploadReportAsync`, imap-resync-after-a-restore-in-process `Sync` -> `SyncAsync`; nothing else. Gates: lint.py 0 findings; verify.py -j 2 (pins p28, win-x64, 82.8 GB free before) all fourteen `verified`; build.py --only all fourteen keys clean. Default taken: the reflow reviewer is the runner's separate run, as in tasks 0248, 0259 and 0260, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-06 18:52 lane-2: verify 14 recipes: 14 verified
- 2026-12-06 18:52 lane-2: reflow review of 14 recipes: a separate reviewer run started
- 2026-12-06 18:57 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-06 18:58 lane-2: verify 14 recipes: 14 verified
- 2026-12-06 18:58 lane-2: gates passed; done
