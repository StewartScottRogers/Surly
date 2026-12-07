# Reflow the C# of part 3, directories and windows logins, for readability (12 recipes)
key: reflow-csharp-03-04-directories-and-windows-logins
kind: reflow
recipes: [ldap-search-with-a-filter-and-scope-from-an-agent, ldap-search-with-a-filter-and-scope-in-csharp, ldap-seed-a-directory-from-an-agent, ldap-seed-a-directory-in-process, ldaps-search-over-tls-from-an-agent, ldaps-search-over-tls-in-csharp, smb-grant-each-user-their-share-from-an-agent, smb-grant-each-user-their-share-in-csharp, smb-upload-to-a-share-from-an-agent, smb-upload-to-a-share-in-csharp, smbs-read-a-share-over-tls-from-an-agent, smbs-read-a-share-over-tls-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/04-directories-and-windows-logins`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 02:48 lane-1: started as author
- 2026-12-07 lane-1: rewrote the 12 C# programs under human-readable-csharp: StartHostAsync(command, rootVariable, rootFolder) and ReadJsonAnswer(result) as in the earlier reflowed chapters; a small record (LdapServer, RunningServer) in place of the captured `urls` dictionary in the two LDAP agent programs; static helpers named for the step (StartLdapServerAsync, AddEntriesAsync, SearchAsync, SeedAsync, ReadDirectoryAsync, BindAsync, BindAsAliceAsync, ChooseServerOptions, ChooseCurlArguments, ChooseCertificateCheck, StartServerOrReportRefusalAsync, UploadAsync/DownloadAsync, TryAsAccountAsync, GrantAccessToReports, DescribeFileOnDisk, NameTheRefusal, ReadStreamText in place of the dense `Content` one-liner); one-operation-per-line LINQ for the entry formatting (DescribeEntries, DescribeEntryOnOneLine), keeping each program's own handling of 
; booleans as questions (wasStartRefused, isWrongPassword, shouldAllowUploads, isFileSizeCapped, hasCertificateFiles, isWriteGrantedToGroup, isRefused); guard clauses for the per-mode branches; explicit types where `var` hid them (`await using var server` became `SurlServer`). Variable `server` kept wherever the prose names `server.Directory`, `server.BoundUrls` or `server.BoundUrl`. `#:package` lines, copyright lines, MCP tool and JSON names, Surl/Curl API names, arguments, file names, exit codes (smbs in-csharp still 58 on a refused start) and recipe.yml unchanged; MSTest not used. recipe.adoc: no edits; no prose names an identifier the programs renamed. Gates: lint.py on the 12 keys 0 findings; verify.py --no-write -j 3 (pins .rel/p29, win-x64) all 12 `verified` (log .rel/verify-0272.log); build.py --only each of the 12 keys clean. Free memory before verify: 84 GB. Default taken: the reflow reviewer is the runner's separate run (as for 0248-0252), so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-07 03:07 lane-1: verify 12 recipes: 12 verified
- 2026-12-07 03:07 lane-1: reflow review of 12 recipes: a separate reviewer run started
- 2026-12-07 03:12 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 03:13 lane-1: verify 12 recipes: 12 verified
- 2026-12-07 03:13 lane-1: gates passed; done
