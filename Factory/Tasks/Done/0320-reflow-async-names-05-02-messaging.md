# Name the Task-returning local functions of part 5, messaging, with the Async suffix (19 recipes)
key: reflow-async-names-05-02-messaging
kind: reflow
recipes: [amqp-bridge-to-amqp-1-0-from-an-agent, amqp-bridge-to-amqp-1-0-in-csharp, amqp-keep-a-queue-across-restarts-from-an-agent, amqp-keep-a-queue-across-restarts-in-csharp, kafka-log-in-over-tls-from-an-agent, kafka-replay-a-topic-from-an-offset-from-an-agent, kafka-replay-a-topic-from-an-offset-in-csharp, mqtt5-refuse-a-publish-by-reason-code-from-an-agent, mqtt5-refuse-a-publish-by-reason-code-in-csharp, mqtt5-share-a-subscription-from-an-agent, mqtt5-share-a-subscription-in-csharp, mqtt5-subscribe-over-websocket-from-an-agent, mqtt5-subscribe-over-websocket-in-csharp, nats-log-in-with-a-token-from-an-agent, nats-log-in-with-a-token-in-csharp, xmpp-ask-what-a-server-offers-from-an-agent, xmpp-ask-what-a-server-offers-in-csharp, xmpp-require-tls-before-login-from-an-agent, xmpp-require-tls-before-login-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/02-messaging`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 23:01 lane-2: started as author
- 2026-12-07 lane-2: done. Renamed 108 Task-returning local functions to the Async suffix across the 19 programs (StartHost, RunCurl, Send, Receive, Publish, Subscribe, Take, Restart, StartServer, StopServer, StartBroker, Produce, Consume, Ask, RunCase, PutOnOrders, UpgradeToTls, the Print*/Show*/WaitFor*/WaitUntil* helpers and the rest); declarations and calls only, 439 lines in 19 .cs files. No recipe.adoc or review.md named a renamed function, so no prose changed; recipe.yml unchanged. verify.py rewrote the ten mcp.json fixtures with CRLF endings only (empty diff with --ignore-cr-at-eol). Gates: lint.py 19 keys 0 findings; verify.py -j 2 19 keys all verified (pins .rel/p31, log .rel/verify-0320.log); build.py --only each key exit 0 (.rel/build-0320.log); fresh reviewer wrote Factory/Reviews/reflow-async-names-05-02-messaging.md, verdict accept, no fixes. No default taken. Nothing staged or committed.
- 2026-12-07 23:17 lane-2: verify 19 recipes: 19 verified
- 2026-12-07 23:17 lane-2: reflow review of 19 recipes: a separate reviewer run started
- 2026-12-07 23:19 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 23:19 lane-2: gates passed; done
