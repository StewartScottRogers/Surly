# Reflow the C# of part 5, messaging, for readability (20 recipes)
key: reflow-csharp-05-02-messaging
kind: reflow
recipes: [amqp-bridge-to-amqp-1-0-from-an-agent, amqp-bridge-to-amqp-1-0-in-csharp, amqp-keep-a-queue-across-restarts-from-an-agent, amqp-keep-a-queue-across-restarts-in-csharp, kafka-log-in-over-tls-from-an-agent, kafka-log-in-over-tls-in-csharp, kafka-replay-a-topic-from-an-offset-from-an-agent, kafka-replay-a-topic-from-an-offset-in-csharp, mqtt5-refuse-a-publish-by-reason-code-from-an-agent, mqtt5-refuse-a-publish-by-reason-code-in-csharp, mqtt5-share-a-subscription-from-an-agent, mqtt5-share-a-subscription-in-csharp, mqtt5-subscribe-over-websocket-from-an-agent, mqtt5-subscribe-over-websocket-in-csharp, nats-log-in-with-a-token-from-an-agent, nats-log-in-with-a-token-in-csharp, xmpp-ask-what-a-server-offers-from-an-agent, xmpp-ask-what-a-server-offers-in-csharp, xmpp-require-tls-before-login-from-an-agent, xmpp-require-tls-before-login-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/05-new-protocols/chapters/02-messaging`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
