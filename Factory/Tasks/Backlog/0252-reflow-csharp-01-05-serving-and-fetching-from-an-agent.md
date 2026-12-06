# Reflow the C# of part 1, serving and fetching from an agent, for readability (18 recipes)
key: reflow-csharp-01-05-serving-and-fetching-from-an-agent
kind: reflow
recipes: [dict-look-up-a-word-from-an-agent, ftp-download-anonymously-from-an-agent, http-build-a-url-from-parts-from-an-agent, http-choose-the-http-version-from-an-agent, http-compare-the-transfer-and-curl-tools-from-an-agent, http-explain-a-405-from-an-agent, http-list-a-servers-files-from-an-agent, http-parse-a-url-before-fetching-from-an-agent, http-read-a-file-back-from-an-agent, http-run-curl-from-an-agent, http-see-what-the-client-sent-from-an-agent, http-serve-and-fetch-from-an-agent, http-stop-a-server-from-an-agent, surl-check-what-curl-supports-from-an-agent, surl-recover-from-a-refused-start-from-an-agent, surl-stop-every-server-from-an-agent, tftp-download-a-file-from-an-agent, ws-receive-a-file-from-an-agent]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/05-serving-and-fetching-from-an-agent`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
