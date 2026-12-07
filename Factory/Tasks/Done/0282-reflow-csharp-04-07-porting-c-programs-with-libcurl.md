# Reflow the C# of part 4, porting c programs with libcurl, for readability (9 recipes)
key: reflow-csharp-04-07-porting-c-programs-with-libcurl
kind: reflow
recipes: [ftp-abort-from-a-progress-callback, http-build-urls-with-the-libcurl-url-api, http-post-a-form-with-curl-mime, http-read-headers-with-curl-easy-header, http-run-many-transfers-with-a-multi-handle, http-share-connections-between-handles, http-take-timings-with-curl-easy-getinfo, sftp-upload-with-a-read-callback, smtp-send-mail-from-a-libcurl-port]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/07-porting-c-programs-with-libcurl`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 05:37 lane-2: started as author
- 2026-12-07 05:47 lane-2: rewrote the 9 programs under human-readable-csharp: domain names (result, responseCode, bytesSent, urlHandle, hostKeyPin, messageLines and the like), named booleans, guard clauses, and short static local functions (urls.cs one per command; multi.cs AddTransfer, DriveTransfersAsync, ReportFinishedTransfers, ReportTransfer; share.cs OpenHandle, FetchAndReport; headers.cs DescribeHeader, DescribeWalkedHeader; timings.cs DescribeTimings). Every C-call comment kept, call order unchanged. No recipe.adoc names a renamed local (they name only `library` and API members), so none changed; recipe.yml untouched. lint 0 findings; verify: all 9 verified; build --only all 9 clean. Fresh reviewer: Factory/Reviews/reflow-csharp-04-07-porting-c-programs-with-libcurl.md, accept with fixes (renamed one boolean in headers.cs, restored a cleanup comment in timings.cs; both re-verified, rebuilt). No defaults taken. Nothing staged or committed.
- 2026-12-07 05:48 lane-2: verify 9 recipes: 9 verified
- 2026-12-07 05:48 lane-2: reflow review of 9 recipes: a separate reviewer run started
- 2026-12-07 05:49 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 05:49 lane-2: gates passed; done
