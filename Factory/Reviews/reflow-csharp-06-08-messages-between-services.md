<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-08-messages-between-services

Verdict: accept with fixes

Scope: the fifteen rewritten programs, read against the human-readable-csharp skill, the old versions (`git diff`), each recipe.yml's expectations and recipe.adoc. Only `*.cs` files changed. Every recipe was run with `build/verify.py --no-write` against the p29 pins (Surl 0.1.17, Curl 0.4.0-preview.13, Windows): all 15 verified before the fixes below, and the five recipes those fixes touched verified again afterwards. Each recipe.adoc pulls its code in as a whole file (`.generated/solution.adoc`), with no tags or line ranges, so moving code around cannot break an include. No recipe.adoc puts a renamed local in backticks. No Surl or Curl API name, tool name, tool argument, `#:package` line or MSTest usage changed.

1. amqp-process-a-work-queue-end-to-end-from-an-agent, `program.cs`. **Fixed.** The rewrite has `var waited = Stopwatch.StartNew();`, a method call, so the skill wants an explicit type; it is now `Stopwatch waited`. Behaviour is unchanged: `BrowseJobs` still browses, stops once nothing is in flight and waits 100 ms between tries for at most 10 s. `WaitUntilEnqueued` still makes at most ten `wait_for_event` calls and throws the same `TimeoutException` text. The tuple return of `Curl` became `record CurlAnswer`, which deconstructs positionally, so the call sites read the same fields. Nit, left as is: the local function parameter `shouldAllowAnonymous` of `StartServer` shadows the top-level local of the same name. This is legal and the values agree.

2. amqp-process-a-work-queue-end-to-end-in-csharp, `program.cs`. **Fixed**, three things:
   - `var waited` became `Stopwatch waited`.
   - The `events:` line made three `CountChanges` calls inside one long interpolation. It is now three named ints, matching the agent sibling.
   - The comment over `BuildWorkerFrames` still said "the first n messages" after the parameter was renamed. It now says "the first acknowledgedCount messages".

   `Enumerable.Range(1, acknowledgedCount)` builds the same ACK frames as the old `for`. `PrintRefusedReceive` prints the same CurlException line, and `ReceiveOneJob` passing `CancellationToken.None` to `ReadToEndAsync` matches the old call, which passed no token.

3. kafka-check-a-consumer-saw-every-record, `check-consumer.cs`. Accept. The three scenario bodies moved into named local functions. The missed-record check, its message, and the exit code 1 or 0 are unchanged. The tuple list became `record LogRecord`. `lastNumberBeforeConsumer` correctly names the 4 or 6 bound that the `late` case depends on.

4. kafka-read-a-topic-log-after-a-test, `check-log.cs`. **Fixed.** One `ReadLogAsync` call was 149 characters long and is now wrapped. `RunTheOrderService` uses `foreach` instead of the indexed loop and still skips `packed` (dropped) or writes `refunded` for `paid` (wrong-value). The comment on the code under test moved with it. `Compare` turned its ternaries into an early `FAIL` return with the same text and exit codes.

5. mqtt-check-retained-state-after-a-run, `check-retained.cs`. Accept. `which` was renamed `scenario`; recipe.adoc never names it. `ChooseBrokerArguments` returns the same three argument lists. `PlanTheRun` and `ChooseExpectedStates` keep the order of publishes and checks. `CheckRetainedState` keeps the old `if`/`else if`/`else` lines and counts, so the summary line and the exit code are unchanged.

6. mqtt-test-a-sensor-to-alert-flow-from-an-agent, `program.cs`. Accept. The `Service` retry loop became `ReadLatestReading`/`SubscribeOnce`: still five tries a second apart, and still a `wait_for_event` after each subscribe. `JoinTheShownLines` filters the same lines, with the two `Where` clauses in the other order, which gives the same result. The comment on `alert.eml` and the curl arguments are unchanged.

7. mqtt-test-a-sensor-to-alert-flow-in-csharp, `program.cs`. Accept. The repeated mail `SurlEventQuery` became `mailDeliveries`. `$"{smtp}"` became `smtp.ToString()`, which is the same string. The Skip(2 + topic length) payload read and the `kept:` fallback are unchanged.

8. nats-stand-in-for-a-service-from-an-agent, `program.cs`. **Fixed.** `var waited` became `Stopwatch waited`. `FindInServerRecord` still polls `get_exchanges` every 100 ms for 10 s, now through `SearchServerRecordOnce`/`JoinChunks`/`DecodeChunk`, and decodes base64 chunks the same way. The record `CurlRun` replaces the 3-tuple, and every printed field is the same.

9. nats-stand-in-for-a-service-in-csharp, `program.cs`. **Fixed.** `var waited` became `Stopwatch waited`. `ReadUntilPong` (a do/while) and `ReadUntilRequestArrives` behave like the old empty-body `while` loops, including at end of stream: the first loops on null and the second returns null. `CountExchangesHolding` counts the same exchanges.

10. redis-test-a-session-that-expires-from-an-agent, `program.cs`. Accept. `SetKey` builds the same `set_key` arguments in the same order and leaves out `expire_ms` for the session with no expiry, as before. `6000`/`60000` are now `6_000`/`60_000`, which are the same values recipe.adoc quotes. `DescribeTimeLeft` keeps the `> 0 and <= 60` rule.

11. redis-test-a-session-that-expires-in-csharp, `program.cs`. Accept. `AskTheAppOrDescribeRefusal` prints the same `app: CurlException ...` line. In `DescribeStoredKey` the try now covers only `GetAsync`, which is the only call that throws `SurlNotFoundException`, and the nested ternary became `DescribeTimeLeft`, which gives the same three answers.

12. signalr-test-a-notification-client, `program.cs`. Accept. Each case is now a named local function. `WaitUntilListening`/`ReadUpToLastPing` are the old `Ready`/`Drain`. `lastPing` is computed once per call, which is safe because no ping is sent while it is in use. The new comment in `ReceiveOnTwoClients` explains why `one` reads up to the last ping first. `NextAsync` keeps its public name, which recipe.adoc uses.

13. stomp-join-a-topic-across-two-protocols-from-an-agent, `join.cs`. Accept. `WaitFor` checks the condition before each 50 ms delay within the limit, the same order as the old `for` conditions, so the ping and `order 1002` waits behave as before. `NewServiceTopic` and `LastOrder` are the same literals, and every printed line is unchanged.

14. stomp-join-a-topic-across-two-protocols-in-csharp, `join.cs`. Accept. `Join` still cancels the subscriber and awaits it whether or not the join succeeded, and returns null when it did not. `HasReceived` keeps the lock. The `stomp-retained` byte count and the `kept on` line are unchanged.

15. ws-test-a-chat-round-trip, `program.cs`. Accept. `BuildServerOptions` adds the same arguments. The frame decoder moved into `DescribeFrames` and `DescribeFrame`, and the nested ternary became a switch on the `TextOpcode`/`CloseOpcode` constants, which gives the same text. The close, then the server-record order, is kept. Nit, left as is: `limit` was renamed `deadline` although it is a duration (20 s). The name still reads clearly.

General: the skill is met throughout. Names state the domain intent, early returns replace `if`/`else` chains, LINQ chains put one operation per line and the nested ternaries are gone. The comments that stayed explain why. Lines that remain over 130 characters are string literals or comments the old code already had.
