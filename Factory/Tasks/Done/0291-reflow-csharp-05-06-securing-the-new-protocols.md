# Reflow the C# of part 5, securing the new protocols, for readability (17 recipes)
key: reflow-csharp-05-06-securing-the-new-protocols
kind: reflow
recipes: [amqps-log-in-over-tls-from-an-agent, amqps-log-in-over-tls-in-csharp, coaps-serve-over-dtls-from-an-agent, coaps-serve-over-dtls-in-csharp, grpcs-call-over-tls-from-an-agent, grpcs-call-over-tls-in-csharp, mcp-require-a-login-for-tools-from-an-agent, mcp-require-a-login-for-tools-in-csharp, rediss-log-in-over-tls-from-an-agent, rediss-log-in-over-tls-in-csharp, signalrs-log-in-to-a-hub-from-an-agent, signalrs-log-in-to-a-hub-in-csharp, socketio-log-in-to-a-namespace-from-an-agent, socketio-log-in-to-a-namespace-in-csharp, stomps-log-in-over-tls-from-an-agent, stomps-log-in-over-tls-in-csharp, xmpp-watch-a-login-from-an-agent]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/05-new-protocols/chapters/06-securing-the-new-protocols`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 08:24 lane-1: started as author
- 2026-12-07 lane-1 (author): rewrote all 17 programs under the human-readable-csharp skill: `scenario` for the case argument, `StartHost` for the two MCP hosts, booleans as questions (`isPlainCoap`, `servesCertificate`, `isCertificateUntrusted`, `allowsPlaintextLogin`), nested ternaries pulled out into methods (`DescribeOutcome`, `LoginFor`, `LoginArguments`, `DescribeRefusal`), `await using (server) { }` blocks flattened, one LINQ operation per line. No output string, argument, tool name, JSON key or exit code changed. No recipe.adoc names a renamed local, so none changed; recipe.yml untouched. Gates, with the p29 pins (Surl v0.1.17, Curl v0.4.0-preview.13): `lint.py <17 keys>` 0 findings; `verify.py -j 2 <17 keys>` all 17 verified; `build.py --only` each key rendered. Fresh reviewer: `Factory/Reviews/reflow-csharp-05-06-securing-the-new-protocols.md`, verdict accept, no behaviour change; I applied its weakest nit (`wentThrough` → `wasSent` in stomps-log-in-over-tls-from-an-agent) before verify reached that recipe, so the verified run includes it. The other nits (a static local function parameter named like a top-level variable, small differences between sibling programs) need no change. Defaults taken: none. Nothing staged or committed.
- 2026-12-07 08:45 lane-1: verify 17 recipes: 17 verified
- 2026-12-07 08:45 lane-1: reflow review of 17 recipes: a separate reviewer run started
- 2026-12-07 08:46 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 08:46 lane-1: gates passed; done
