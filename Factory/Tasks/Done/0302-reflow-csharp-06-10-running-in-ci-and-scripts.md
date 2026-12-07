# Reflow the C# of part 6, running in ci and scripts, for readability (14 recipes)
key: reflow-csharp-06-10-running-in-ci-and-scripts
kind: reflow
recipes: [curl-build-test-urls-safely, curl-check-what-a-build-supports, surl-keep-the-server-log-for-a-failed-run-from-an-agent, surl-keep-the-server-log-for-a-failed-run-in-csharp, surl-repeat-a-failure-with-a-fixed-seed-from-an-agent, surl-repeat-a-failure-with-a-fixed-seed-in-csharp, surl-run-a-test-server-in-ci-from-an-agent, surl-run-a-test-server-in-ci-in-csharp, surl-run-tests-in-parallel-without-clashes-from-an-agent, surl-run-tests-in-parallel-without-clashes-in-csharp, surl-send-server-logs-to-test-output, surl-smoke-test-every-listener-from-an-agent, surl-smoke-test-every-listener-in-csharp, surl-stop-servers-cleanly-in-teardown]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/10-running-in-ci-and-scripts`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 12:22 lane-2: started as author
- 2026-12-07 lane-2 (author): rewrote all 14 programs under human-readable-csharp. Shared changes: the two MCP hosts start through one `StartHost` helper; top-level flow reduced to named steps (guard clauses for the side scenarios first); multi-value declarations split; booleans named as questions; `IsError == true` became `IsError is true`; LINQ one operation per line; tuple returns replaced by records where they crossed methods (`WorkerResult`, `CurlAnswer`). Output text, exit codes, `#:package` lines, tool names, arguments, file names and copyright lines unchanged. No `recipe.adoc` changed: the only names of the recipes' own that the prose uses, `TestOutputWriter` and `Smoke`, were kept. Gates: `lint.py` 14 keys, 0 findings; `verify.py -j 2` with the p29 pins (Surl v0.1.17, Curl v0.4.0-preview.13), all 14 `verified` (`.rel/verify-0302.log`); `build.py --only` for all 14, exit 0 (`.rel/build-0302.log`). Peak free memory before verify was 75.9 GB. The fresh reviewer run (`Factory/Reviews/reflow-csharp-06-10-running-in-ci-and-scripts.md`) is the runner's job, so that part of the fifth box is still open. No defaults taken. Nothing staged.
- 2026-12-07 12:30 lane-2: verify 14 recipes: 14 verified
- 2026-12-07 12:30 lane-2: reflow review of 14 recipes: a separate reviewer run started
- 2026-12-07 12:32 lane-2: reflow review written; the reviewer changed 2 recipe(s)
- 2026-12-07 12:33 lane-2: verify 14 recipes: 14 verified
- 2026-12-07 12:33 lane-2: gates passed; done
