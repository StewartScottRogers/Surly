# Name the Task-returning local functions of part 5, messaging, with the Async suffix (19 recipes)
key: reflow-async-names-05-02-messaging
kind: reflow
recipes: [amqp-bridge-to-amqp-1-0-from-an-agent, amqp-bridge-to-amqp-1-0-in-csharp, amqp-keep-a-queue-across-restarts-from-an-agent, amqp-keep-a-queue-across-restarts-in-csharp, kafka-log-in-over-tls-from-an-agent, kafka-replay-a-topic-from-an-offset-from-an-agent, kafka-replay-a-topic-from-an-offset-in-csharp, mqtt5-refuse-a-publish-by-reason-code-from-an-agent, mqtt5-refuse-a-publish-by-reason-code-in-csharp, mqtt5-share-a-subscription-from-an-agent, mqtt5-share-a-subscription-in-csharp, mqtt5-subscribe-over-websocket-from-an-agent, mqtt5-subscribe-over-websocket-in-csharp, nats-log-in-with-a-token-from-an-agent, nats-log-in-with-a-token-in-csharp, xmpp-ask-what-a-server-offers-from-an-agent, xmpp-ask-what-a-server-offers-in-csharp, xmpp-require-tls-before-login-from-an-agent, xmpp-require-tls-before-login-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/02-messaging`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
