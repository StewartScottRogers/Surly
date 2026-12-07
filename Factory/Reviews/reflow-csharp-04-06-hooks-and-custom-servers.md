<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-04-06-hooks-and-custom-servers

Verdict: accept

I ran all four recipes with `verify.py --no-write` against the p29 pins (Surl v0.1.17, Curl v0.4.0-preview.13). Every case of every recipe verified. I made no fixes. Every diff hunk starts below the `using` lines, so no `#:package` line changed. Every Surl and Curl API name is unchanged. None of these recipes has MSTest code. No recipe.adoc names a program identifier that was renamed: three include only the generated solution, and the smtp recipe includes `on-delivery.cs` whole. So no prose needed changing.

1. http-catch-a-hook-that-fails, `program.cs`. Each `switch` case is now one named scenario method, such as `ShowADecisionThatThrows` or `ShowFaultsTheServerCannotApply`. Locals were renamed: `which` to `scenario`, `scope` to `everyHttpCommand`, `failed` to `hookFailures`, and `last` to `lastFailureSequence`. Helpers were renamed too: `Get` to `FetchReport`, `Next` to `WaitForNextFailure`, and `Failure` to `DescribeNextFailure`. The equality test is now the named boolean `isThisOverride`. In the refused case, the inline `new[] { ... }` became a named collection, `faultsTheCommandStageCannotApply`. The order of requests, waits and prints is unchanged. Accepted.
2. http-change-an-answer-per-request, `program.cs`. The decision lambda is now the local function `DecideTheAnswer(FaultPoint)`. It uses a guard: null when the path is not broken, otherwise `ProtocolError("503")`. That is the same answer the old nullable ternary gave. The comment on why the dictionary is concurrent was moved up beside the dictionary. Renames: `broken` to `brokenPaths`, `seen` to `requestsAskedAbout`, `id` to `overrideId`, and `Get` to `Fetch`. In the remove case, the two `Remove` calls still run in the same order, now through the named `wasRemoved` and `wasRemovedAgain`. The event case builds its `FaultApplied` query once instead of twice, which changes nothing it prints. Accepted.
3. smtp-collect-mail-with-an-event-callback, `on-delivery.cs`. This is the largest change and I checked it line by line.
   - Scenario dispatch: the `switch` statement became a `switch` expression over named `Task<bool>` methods, and only the chosen arm runs.
   - Query name: the nested ternary for the query's `Name` is now `MailboxToWatch`, a static switch.
   - Callback: the curried `callback` lambda is now `RecordingCallback`, `RecordTheChange`, `DescribeTheDelivery`, `ReadTheDeliveredMessage`, `SubjectLineOf` and `AcknowledgeToTheApp`. The byte comparison and the exchange text are computed before the react delivery, as before. `subjectLine["Subject: ".Length..]` equals the old `subject[9..]`.
   - Dispose case: `didCallbackRun && await WaitForRuns(witnessRuns, 2)` short-circuits just as the old `ok = ok && ...` loop did.
   - Registration and output: the callbacks are still registered in the order first, second, witness, failing. The final print order is unchanged: callback lines, then `app holds`, then `callback ran`, then the failure line and exit code.
   - Disposal: the old code stood `first` in for the absent second and failing callbacks, so `first` was disposed more than once. They are now `null`. This changes nothing that is printed.

   Accepted.
4. surl-serve-your-own-protocol-in-process, `own-protocol.cs`. The `case "session" or "events"` with its inner `break` is now two cases sharing `RunOneSessionUntilItEnds`, which prints the session and returns the `ExchangeEnded` event. The two `x == "" ? "nothing back" : x` ternaries became `DescribeReply`. `Talk` became `RunSession`, `silence` became `silenceBeforeSending`, and `Escape` became `ShowLineEndings`. The scheme ternary is now a named `registeredScheme`, with a comment on the taken case. In `EchoServer`, the loop body moved into `AnswerEachCompleteLine`. That method returns true when the session is over, and `ServeAsync` then returns, just as the old inner `return` did. `lineSoFar` still carries a partial line across reads. Accepted.
5. Nits, not fixed:
   - `EchoServer.ServeAsync` still assigns inside the `while` condition (`(bytesRead = await ...) > 0`). The skill would rather not, but it is the usual read-loop idiom and it reads plainly.
   - `DecideTheAnswer` tests `if (!isPathBroken)`. `if (isPathBroken)` returning the fault first would avoid the negation.

   Neither is worth a send-back.
