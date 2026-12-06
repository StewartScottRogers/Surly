# Reflow the C# of part 2, diagnosing from what was recorded, for readability (14 recipes)
key: reflow-csharp-02-12-diagnosing-from-what-was-recorded
kind: reflow
recipes: [ftp-diagnose-a-refused-login-from-an-agent, ftp-find-uploads-under-a-folder, ftp-find-which-account-uploaded-a-file-from-an-agent, ftp-find-which-account-uploaded-a-file-in-csharp, http-diagnose-a-404-from-an-agent, http-find-the-client-that-misbehaved-from-an-agent, http-find-the-client-that-misbehaved-in-csharp, http-notice-dropped-exchanges, http-reproduce-a-bug-report-from-an-agent, http-tell-which-listener-was-used-from-an-agent, http-tell-which-listener-was-used-in-csharp, smtp-explain-why-mail-did-not-arrive-from-an-agent, smtp-see-exactly-what-an-app-sent-from-an-agent, smtp-see-exactly-what-an-app-sent-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/12-diagnosing-from-what-was-recorded`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
