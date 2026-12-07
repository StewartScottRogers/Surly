<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-05-02-messaging

Verdict: accept with fixes

Scope: the 20 recipes of Part 5, chapter 2 (messaging). Only `*.cs` files changed. Each diff was read against the skill and against the program it replaced. Every printed string, every case branch, every call order and every bound (retry counts, deadlines, timeouts) was checked against the old code. All 20 `verified.yml` files are newer than the edits and show `status: verified` with no failing case. No `#:package` line, `using` directive, Surl or Curl API name, MCP tool name or tool parameter changed, and no tests were touched (none of these programs has MSTest tests). The `recipe.adoc` files name only API types, MCP tools and parameters, case names and protocol terms. None of them names a program identifier that the reflow renamed.

## Findings

1. **xmpp-ask-what-a-server-offers-from-an-agent, `discover.cs`: fixed.** A `string` holding `"yes"`/`"no"` was named `isToolError`. That reads as a boolean, which breaks skill rule 1. Renamed it to `toolErrorWord`, the name the other agent programs in this chapter use for the same value. The output does not change.
2. **xmpp-require-tls-before-login-from-an-agent, `program.cs`: fixed.** The same problem was in `PrintStartRefusal`: `string isToolError` is now `toolErrorWord`. The output does not change.
3. **amqp-keep-a-queue-across-restarts-from-an-agent, `program.cs`: no change needed.** In the `twice` case the old code reset `lastSequence = 0` before sending `job-4`, and the new `QueueAJobAndRestartTwice` leaves that out. Behaviour is the same: the restart just before it calls `StartServer`, which already sets `lastSequence = 0`, and `Take` does not move it.
4. **mqtt5-refuse-a-publish-by-reason-code-from-an-agent and mqtt5-subscribe-over-websocket-from-an-agent, `program.cs`: no change needed.** `Subscribe` now reads `standardError` only when a call is refused and `standardOutput` only when it succeeds. The old code read both every time. On every verified path both streams exist, so the output is the same.
5. **mqtt5-share-a-subscription-in-csharp, `share.cs`: no change needed.** `WaitUntilEverySubscriberHoldsAPing` and `WaitForEveryJobToArrive` replace the old `for` loops. They still publish at most 100 pings with 101 readiness checks, and still make at most 100 polls of 100 ms. The `FAIL: not all subscribed within 20 s` exit is the same.

The other 15 programs need no finding. Each one now starts its hosts through a shared `StartHost` helper and uses intent names, guard clauses, one-operation-per-line LINQ and explicit types. Each was checked for unchanged output and branching.

The two renames are local and change no output. They were not re-verified, because `verify.py` was not run after them.
