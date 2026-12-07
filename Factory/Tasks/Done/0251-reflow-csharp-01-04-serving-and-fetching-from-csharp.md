# Reflow the C# of part 1, serving and fetching from csharp, for readability (22 recipes)
key: reflow-csharp-01-04-serving-and-fetching-from-csharp
kind: reflow
recipes: [dict-look-up-a-word-in-csharp, ftp-download-with-curl-api, gopher-fetch-a-menu-in-csharp, http-cancel-a-download-midway, http-catch-a-refused-start, http-choose-the-http-version-in-csharp, http-fetch-from-a-surl-process, http-plug-curl-into-httpclient, http-record-what-the-client-sent, http-report-download-progress, http-run-two-servers-in-one-program, http-serve-a-folder-from-disk-in-process, http-serve-and-fetch-in-process, http-serve-files-from-memory, http-set-client-defaults-once, http-show-the-response-headers-in-csharp, http-stop-a-server-and-read-its-exit-code, http-stream-a-large-download-to-disk, http-turn-a-404-into-an-exception, surl-pass-any-option-through-in-process, surl-read-the-server-log-in-process, ws-receive-a-message-with-curl-api]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/04-serving-and-fetching-from-csharp`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 15:48 lane-2: started as author
- 2026-12-06 16:11 lane-2: verify 22 recipes: 22 verified
- 2026-12-06 16:11 lane-2: reflow review of 22 recipes: a separate reviewer run started
- 2026-12-06 16:19 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-06 16:21 lane-2: verify 22 recipes: 22 verified
- 2026-12-06 16:21 lane-2: gates passed; done
