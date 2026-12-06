# Reflow the C# of part 3, directories and windows logins, for readability (12 recipes)
key: reflow-csharp-03-04-directories-and-windows-logins
kind: reflow
recipes: [ldap-search-with-a-filter-and-scope-from-an-agent, ldap-search-with-a-filter-and-scope-in-csharp, ldap-seed-a-directory-from-an-agent, ldap-seed-a-directory-in-process, ldaps-search-over-tls-from-an-agent, ldaps-search-over-tls-in-csharp, smb-grant-each-user-their-share-from-an-agent, smb-grant-each-user-their-share-in-csharp, smb-upload-to-a-share-from-an-agent, smb-upload-to-a-share-in-csharp, smbs-read-a-share-over-tls-from-an-agent, smbs-read-a-share-over-tls-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/04-directories-and-windows-logins`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
