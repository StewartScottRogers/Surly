# Reflow the C# of part 6, diagnosing a failing client, for readability (20 recipes)
key: reflow-csharp-06-09-diagnosing-a-failing-client
kind: reflow
recipes: [ftp-find-why-a-transfer-hangs, ftp-see-which-command-broke-a-transfer-from-an-agent, ftp-see-which-command-broke-a-transfer-in-csharp, http-compare-a-good-and-a-bad-request-from-an-agent, http-compare-a-good-and-a-bad-request-in-csharp, http-diagnose-a-client-from-its-exchanges, http-diagnose-a-login-loop, http-find-the-request-that-failed-from-an-agent, http-find-the-request-that-failed-in-csharp, http-find-which-client-sent-bad-requests, http-print-the-failing-exchange, http-reproduce-a-bug-report-as-a-test, imap-find-why-a-client-sees-no-mail, mqtt-find-why-a-subscriber-missed-a-message, s3-explain-a-signature-mismatch, smtp-explain-why-mail-never-arrived, smtp-see-why-mail-was-refused-from-an-agent, smtp-see-why-mail-was-refused-in-csharp, surl-spot-a-truncated-recording, surl-summarise-a-test-run-from-events]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/09-diagnosing-a-failing-client`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 12:02 lane-1: started as author
- 2026-12-07 lane-1: done. The C# of all 20 recipes was rewritten under the human-readable-csharp skill, by four author subagents working on groups of 4 to 6 recipes. Only the 20 `.cs` files changed. No recipe.adoc needed an edit: the reviewer restored `before` in http-print-the-failing-exchange so it still matches the recipe.adoc text `Exchanges[before]`. recipe.yml, `#:` lines, API names, arguments and copyright lines are unchanged. Gates, against pins p29 (Surl 0.1.17, Curl 0.4.0-preview.13): `lint.py` on the 20 keys gives 0 findings; `verify.py -j 1` marks all 20 `verified`, and every verified.yml is newer than its program (logs `.rel/verify-0301-{A,B,C,D}.log`); `build.py --only` renders all 20. One compile error during authoring (http-find-the-request-that-failed-in-csharp: `BoundUrl` is a `Uri`) was fixed and re-verified. A fresh reviewer gave verdict accept in `Factory/Reviews/reflow-csharp-06-09-diagnosing-a-failing-client.md`. Its five minor fixes, mostly flattening nesting deeper than two levels, cover six recipes, and those six were re-linted, re-verified and rebuilt. No defaults taken. Nothing staged or committed.
- 2026-12-07 12:19 lane-1: verify 20 recipes: 20 verified
- 2026-12-07 12:20 lane-1: reflow review of 20 recipes: a separate reviewer run started
- 2026-12-07 12:22 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 12:22 lane-1: gates passed; done
