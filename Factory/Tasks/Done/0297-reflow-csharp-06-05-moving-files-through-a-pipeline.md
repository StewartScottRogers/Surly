# Reflow the C# of part 6, moving files through a pipeline, for readability (19 recipes)
key: reflow-csharp-06-05-moving-files-through-a-pipeline
kind: reflow
recipes: [ftp-check-an-upload-landed-intact, ftp-copy-a-report-from-ftp-to-s3-from-an-agent, ftp-copy-a-report-from-ftp-to-s3-in-csharp, ftp-handle-a-full-disk-during-upload-from-an-agent, ftp-handle-a-full-disk-during-upload-in-csharp, ftp-resume-a-dropped-download-from-an-agent, ftp-resume-a-dropped-download-in-csharp, http-cancel-a-stuck-transfer, http-download-many-files-in-parallel-from-an-agent, http-download-many-files-in-parallel-in-csharp, http-report-progress-of-a-large-upload, http-skip-unchanged-files-with-etags-from-an-agent, http-skip-unchanged-files-with-etags-in-csharp, http-stream-a-download-and-hash-it, s3-audit-a-bucket-after-a-sync, sftp-upload-a-batch-and-verify-it-from-an-agent, sftp-upload-a-batch-and-verify-it-in-csharp, surl-recover-a-pipeline-from-a-midway-fault-from-an-agent, surl-recover-a-pipeline-from-a-midway-fault-in-csharp]
depends: [revise-http-download-many-files-in-parallel-in-csharp-flaky-cap]
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/05-moving-files-through-a-pipeline`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 10:23 lane-1: started as author
- 2026-12-07 lane-1 (author): rewrote all 19 programs under the human-readable-csharp skill (four parallel sub-runs). Shared StartHost for the MCP hosts (as in 0296); which/here/id/url became scenario/workingFolder/serverId/serverUrl and similar domain names; nested ternaries replaced by switches or Describe* methods; dense polling loops became named Wait* methods with named booleans (same intervals and limits); curl answer tuples became records (CurlAnswer, CurlOutcome, StreamedDownload); each step moved into a short method with guard clauses; LINQ one operation per line. The 250 ms response hold in http-download-many-files-in-parallel-in-csharp (task 0306) is kept as it was. Names the adocs use kept: ProgressLog, Sync, TestClock, Advance. Printed lines, order and exit codes unchanged; git diff shows no change to any #:package/#:sdk/#:project or copyright line; only the 19 .cs files changed. recipe.adoc: no change needed (no adoc names a renamed identifier or includes a .cs region). lint.py <19 keys>: 0 findings. verify.py -j 1 on .rel/p29 (Surl v0.1.17, Curl v0.4.0-preview.13), Windows: 19 of 19 verified on the first run (.rel/verify-0297-A..D.log). build.py --only, once per key: exit 0 for all 19 (.rel/build-0297-A..D.log). Note: build.py takes one key per --only, so the Acceptance line's `--only <key> ...` means one --only per key. Review box left for the runner's fresh reviewer. Defaults taken: none. Nothing staged or committed.
- 2026-12-07 10:39 lane-1: verify 19 recipes: 19 verified
- 2026-12-07 10:39 lane-1: reflow review of 19 recipes: a separate reviewer run started
- 2026-12-07 10:42 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 10:45 lane-1: verify 19 recipes: 19 verified
- 2026-12-07 10:45 lane-1: gates passed; done
