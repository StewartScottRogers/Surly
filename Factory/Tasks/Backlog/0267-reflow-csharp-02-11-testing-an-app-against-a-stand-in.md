# Reflow the C# of part 2, testing an app against a stand in, for readability (17 recipes)
key: reflow-csharp-02-11-testing-an-app-against-a-stand-in
kind: reflow
recipes: [ftp-check-an-app-cleaned-up-from-an-agent, ftp-check-an-app-cleaned-up-in-csharp, ftp-check-an-app-uploaded-the-right-file-from-an-agent, ftp-check-an-app-uploaded-the-right-file-in-csharp, http-answer-one-path-with-an-error, http-test-a-wait-with-a-fake-clock, imap-check-the-flags-an-app-left-from-an-agent, imap-check-the-flags-an-app-left-in-csharp, mqtt-check-an-app-published-a-reading-from-an-agent, mqtt-check-an-app-published-a-reading-in-csharp, smtp-check-an-app-sent-the-right-mail-from-an-agent, smtp-check-an-app-sent-the-right-mail-in-csharp, smtp-fail-a-test-on-mail-to-another-domain-from-an-agent, smtp-fail-a-test-on-mail-to-another-domain-in-csharp, smtp-wait-for-mail-from-an-app-process, tftp-check-a-device-fetched-its-config-from-an-agent, tftp-check-a-device-fetched-its-config-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/11-testing-an-app-against-a-stand-in`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
