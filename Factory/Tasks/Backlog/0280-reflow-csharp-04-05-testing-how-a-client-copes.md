# Reflow the C# of part 4, testing how a client copes, for readability (17 recipes)
key: reflow-csharp-04-05-testing-how-a-client-copes
kind: reflow
recipes: [ftp-run-out-of-space-on-upload-from-an-agent, ftp-run-out-of-space-on-upload-in-csharp, http-cut-a-download-off-halfway-from-an-agent, http-cut-a-download-off-halfway-in-csharp, http-fault-until-a-client-retries-from-an-agent, http-recover-from-a-dropped-connection-from-an-agent, http-recover-from-a-dropped-connection-in-csharp, http-retry-through-a-busy-server-from-an-agent, http-retry-through-a-busy-server-in-csharp, http-slow-down-one-path-from-an-agent, http-slow-down-one-path-in-csharp, imap-fail-one-command-from-an-agent, imap-fail-one-command-in-csharp, sftp-refuse-the-first-login-from-an-agent, sftp-refuse-the-first-login-in-csharp, smtp-answer-try-later-from-an-agent, smtp-answer-try-later-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/05-testing-how-a-client-copes`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
