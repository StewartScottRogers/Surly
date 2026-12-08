# Name the Task-returning local functions of part 6, moving files through a pipeline, with the Async suffix (19 recipes)
key: reflow-async-names-06-05-moving-files-through-a-pipeline
kind: reflow
recipes: [ftp-check-an-upload-landed-intact, ftp-copy-a-report-from-ftp-to-s3-from-an-agent, ftp-copy-a-report-from-ftp-to-s3-in-csharp, ftp-handle-a-full-disk-during-upload-from-an-agent, ftp-handle-a-full-disk-during-upload-in-csharp, ftp-resume-a-dropped-download-from-an-agent, ftp-resume-a-dropped-download-in-csharp, http-cancel-a-stuck-transfer, http-download-many-files-in-parallel-from-an-agent, http-download-many-files-in-parallel-in-csharp, http-report-progress-of-a-large-upload, http-skip-unchanged-files-with-etags-from-an-agent, http-skip-unchanged-files-with-etags-in-csharp, http-stream-a-download-and-hash-it, s3-audit-a-bucket-after-a-sync, sftp-upload-a-batch-and-verify-it-from-an-agent, sftp-upload-a-batch-and-verify-it-in-csharp, surl-recover-a-pipeline-from-a-midway-fault-from-an-agent, surl-recover-a-pipeline-from-a-midway-fault-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/05-moving-files-through-a-pipeline`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 00:52 lane-2: started as author
- 2026-12-08 lane-2 (author): renamed every Task-returning local function in the 19 recipes to end in `Async`, with every call and method-group use (`Select(DownloadOneFileAsync)`, the steps list in surl-recover-a-pipeline-from-a-midway-fault-in-csharp). 249 lines changed in 19 `*.cs` files: StartHost, Curl, Fetch, Sync, Put, Upload, ReadFile, StartServer, CallSurl and the rest. Synchronous helpers, string literals, `Curl.Api` and the .NET and MCP SDK names are untouched. One `recipe.adoc` named a renamed function: http-skip-unchanged-files-with-etags-in-csharp, `Sync` → `SyncAsync`. No `recipe.yml` changed. Gates against pins .rel/p31: lint 0 findings; verify all 19 verified (.rel/verify-0330.log); build --only for all 19 keys clean (.rel/build-0330.log). Fresh reviewer: Factory/Reviews/reflow-async-names-06-05-moving-files-through-a-pipeline.md, verdict accept, no fixes. No defaults taken. Nothing staged or committed.
- 2026-12-08 01:03 lane-2: verify 19 recipes: 19 verified
- 2026-12-08 01:03 lane-2: reflow review of 19 recipes: a separate reviewer run started
- 2026-12-08 01:05 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 01:05 lane-2: gates passed; done
