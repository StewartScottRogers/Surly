# Reflow the C# of part 1, watching and asking surl, for readability (4 recipes)
key: reflow-csharp-01-03-watching-and-asking-surl
kind: reflow
recipes: [http-check-headers-reach-the-server-from-an-agent, http-check-headers-reach-the-server-in-csharp, http-see-both-sides-of-a-request-from-an-agent, http-see-both-sides-of-a-request-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/03-watching-and-asking-surl`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 15:38 lane-1: started as author
- 2026-12-06 lane-1 (author): rewrote the four programs under human-readable-csharp: hosts started by `StartHostAsync`, the request and server start in their own static methods, guard clauses in place of nested conditions, LINQ one operation per line, polling loops as `while` with the same 100 ms delay and 10 s cap. One recipe-local rename the prose names: `Build` → `BuildRequest` (http-check-headers-reach-the-server-in-csharp/recipe.adoc, one line). `lint.py` 0 findings; `verify.py` all four `verified` (Windows, pins p28: Surl v0.1.16, Curl v0.4.0-preview.13); `build.py --only` the four keys clean. verify rewrote the two `mcp.json` with CRLF only; restored to HEAD. Fresh reviewer: verdict accept, `Factory/Reviews/reflow-csharp-01-03-watching-and-asking-surl.md` (three style nits left as they are). No defaults taken. Nothing staged or committed.
- 2026-12-06 15:44 lane-1: verify 4 recipes: 4 verified
- 2026-12-06 15:44 lane-1: reflow review of 4 recipes: a separate reviewer run started
- 2026-12-06 15:48 lane-1: reflow review written; the reviewer changed 4 recipe(s)
- 2026-12-06 15:48 lane-1: verify 4 recipes: 4 verified
- 2026-12-06 15:48 lane-1: gates passed; done
