# Reflow the C# of part 4, proxies and tunnels, for readability (14 recipes)
key: reflow-csharp-04-08-proxies-and-tunnels
kind: reflow
recipes: [http-fail-a-proxy-tunnel-from-an-agent, http-fail-a-proxy-tunnel-in-csharp, http-require-a-proxy-login-from-an-agent, http-require-a-proxy-login-in-csharp, http-run-a-test-proxy-from-an-agent, http-run-a-test-proxy-in-csharp, https-run-an-https-proxy-from-an-agent, https-run-an-https-proxy-in-csharp, https-tunnel-through-a-proxy-from-an-agent, https-tunnel-through-a-proxy-in-csharp, socks5-relay-through-a-socks-proxy-from-an-agent, socks5-relay-through-a-socks-proxy-in-csharp, socks5-require-a-socks-login-from-an-agent, socks5-require-a-socks-login-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/08-proxies-and-tunnels`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
