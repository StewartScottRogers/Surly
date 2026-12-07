# Reflow the C# of part 6, moving files through a pipeline, for readability (19 recipes)
key: reflow-csharp-06-05-moving-files-through-a-pipeline
kind: reflow
recipes: [ftp-check-an-upload-landed-intact, ftp-copy-a-report-from-ftp-to-s3-from-an-agent, ftp-copy-a-report-from-ftp-to-s3-in-csharp, ftp-handle-a-full-disk-during-upload-from-an-agent, ftp-handle-a-full-disk-during-upload-in-csharp, ftp-resume-a-dropped-download-from-an-agent, ftp-resume-a-dropped-download-in-csharp, http-cancel-a-stuck-transfer, http-download-many-files-in-parallel-from-an-agent, http-download-many-files-in-parallel-in-csharp, http-report-progress-of-a-large-upload, http-skip-unchanged-files-with-etags-from-an-agent, http-skip-unchanged-files-with-etags-in-csharp, http-stream-a-download-and-hash-it, s3-audit-a-bucket-after-a-sync, sftp-upload-a-batch-and-verify-it-from-an-agent, sftp-upload-a-batch-and-verify-it-in-csharp, surl-recover-a-pipeline-from-a-midway-fault-from-an-agent, surl-recover-a-pipeline-from-a-midway-fault-in-csharp]
depends: [revise-http-download-many-files-in-parallel-in-csharp-flaky-cap]
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/05-moving-files-through-a-pipeline`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
