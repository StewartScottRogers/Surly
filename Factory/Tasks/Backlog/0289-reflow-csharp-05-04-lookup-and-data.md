# Reflow the C# of part 5, lookup and data, for readability (13 recipes)
key: reflow-csharp-05-04-lookup-and-data
kind: reflow
recipes: [dns-add-a-zone-from-an-agent, dns-read-answers-as-json-from-an-agent, dns-read-answers-as-json-in-csharp, dns-resolve-names-over-tls-from-an-agent, dns-resolve-names-over-tls-in-csharp, dns-seed-zones-for-a-test-class, dns-transfer-a-whole-zone-from-an-agent, dns-transfer-a-whole-zone-in-csharp, redis-expire-a-key-from-an-agent, redis-expire-a-key-in-csharp, redis-keep-keys-apart-in-databases-from-an-agent, redis-keep-keys-apart-in-databases-in-csharp, redis-seed-keys-from-an-agent]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/05-new-protocols/chapters/04-lookup-and-data`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 07:44 lane-1: started as author
- 2026-12-07 07:46 lane-1: failed: agent exited 143: Warning: this sign-in ends between 2026-12-08 and 2026-12-11 (in 1 day at the earliest). Renewing it does not move those dates. Run claude auth login before then, or use claude setup-token for unattended jobs. 
