# Reflow the C# of part 4, newer http, for readability (6 recipes)
key: reflow-csharp-04-01-newer-http
kind: reflow
recipes: [http-multiplex-requests-over-http2-from-an-agent, http-multiplex-requests-over-http2-in-csharp, https-fall-back-when-http3-is-missing-from-an-agent, https-fall-back-when-http3-is-missing-in-csharp, https-move-a-client-to-http3-from-an-agent, https-move-a-client-to-http3-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/01-newer-http`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 04:13 lane-1: started as author
- 2026-12-07 lane-1 (author): rewrote the six programs under human-readable-csharp: scenario/boolean-question names, a StartHost helper for the two MCP hosts, warm-up, retry, polling and reporting moved into named local functions, one-operation-per-line LINQ, alt-svc file fields named in the agent move-to-http3. Output, exit codes, retry bounds (20 agent, 10 C#) and 10 s polls unchanged. No recipe.adoc names a renamed local, so none changed; recipe.yml untouched. lint.py 0 findings; verify.py (pins .rel/p29, Windows) all six verified; build.py --only all six rendered. Fresh reviewer: Factory/Reviews/reflow-csharp-04-01-newer-http.md, accept with fixes (three `var` Stopwatch locals made explicit; lint, verify, build re-run green). No defaults taken. Nothing staged or committed.
- 2026-12-07 04:28 lane-1: verify 6 recipes: 6 verified
- 2026-12-07 04:28 lane-1: reflow review of 6 recipes: a separate reviewer run started
- 2026-12-07 04:31 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 04:31 lane-1: gates passed; done
