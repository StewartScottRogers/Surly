# Reflow the C# of part 6, diagnosing a failing client, for readability (20 recipes)
key: reflow-csharp-06-09-diagnosing-a-failing-client
kind: reflow
recipes: [ftp-find-why-a-transfer-hangs, ftp-see-which-command-broke-a-transfer-from-an-agent, ftp-see-which-command-broke-a-transfer-in-csharp, http-compare-a-good-and-a-bad-request-from-an-agent, http-compare-a-good-and-a-bad-request-in-csharp, http-diagnose-a-client-from-its-exchanges, http-diagnose-a-login-loop, http-find-the-request-that-failed-from-an-agent, http-find-the-request-that-failed-in-csharp, http-find-which-client-sent-bad-requests, http-print-the-failing-exchange, http-reproduce-a-bug-report-as-a-test, imap-find-why-a-client-sees-no-mail, mqtt-find-why-a-subscriber-missed-a-message, s3-explain-a-signature-mismatch, smtp-explain-why-mail-never-arrived, smtp-see-why-mail-was-refused-from-an-agent, smtp-see-why-mail-was-refused-in-csharp, surl-spot-a-truncated-recording, surl-summarise-a-test-run-from-events]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/09-diagnosing-a-failing-client`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
