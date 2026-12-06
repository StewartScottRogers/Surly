# Reflow the C# of part 1, finding out why a fetch failed, for readability (8 recipes)
key: reflow-csharp-01-08-finding-out-why-a-fetch-failed
kind: reflow
recipes: [http-fail-a-script-on-a-missing-file-from-an-agent, http-fail-a-script-on-a-missing-file-in-csharp, http-retry-until-the-server-is-up-from-an-agent, http-retry-until-the-server-is-up-in-csharp, http-tell-a-dead-server-from-a-missing-file-from-an-agent, http-tell-a-dead-server-from-a-missing-file-in-csharp, surl-recover-when-a-port-is-taken-from-an-agent, surl-recover-when-a-port-is-taken-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/08-finding-out-why-a-fetch-failed`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
