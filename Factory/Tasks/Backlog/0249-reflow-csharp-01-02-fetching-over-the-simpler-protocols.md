# Reflow the C# of part 1, fetching over the simpler protocols, for readability (18 recipes)
key: reflow-csharp-01-02-fetching-over-the-simpler-protocols
kind: reflow
recipes: [dict-match-words-by-prefix-from-an-agent, dict-match-words-by-prefix-in-csharp, ftp-choose-how-curl-walks-folders-from-an-agent, ftp-choose-how-curl-walks-folders-in-csharp, ftp-choose-passive-or-active-mode-from-an-agent, ftp-choose-passive-or-active-mode-in-csharp, ftp-read-a-files-size-and-date-from-an-agent, ftp-read-a-files-size-and-date-in-csharp, gopher-walk-menus-into-subfolders-from-an-agent, gopher-walk-menus-into-subfolders-in-csharp, telnet-hold-a-line-session-from-an-agent, telnet-hold-a-line-session-in-csharp, tftp-choose-a-block-size-from-an-agent, tftp-choose-a-block-size-in-csharp, ws-list-a-folder-over-websocket-from-an-agent, ws-list-a-folder-over-websocket-in-csharp, ws-receive-a-large-file-in-frames-from-an-agent, ws-receive-a-large-file-in-frames-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/02-fetching-over-the-simpler-protocols`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
