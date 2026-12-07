<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-12-diagnosing-from-what-was-recorded

Verdict: accept with fixes

All 14 programs were read against their pre-reflow text (`git diff`). No output line, its order, its wording, or an exit code changed: each extracted method prints what the inline code printed, in the same order, and every early return matches the old branch. Every recipe's verified.yml (written after the edits) shows all cases passing on Surl 0.1.17 and Curl 0.4.0-preview.13. No `#:package` line, Surl or Curl API name, or MCP tool or argument name changed; the only `using` lines added are `System.Diagnostics` and `System.Collections.Concurrent`, which replace fully qualified names. None of these recipes has MSTest. No recipe.adoc names a program identifier that was renamed; the code names the prose uses (`Received`, `Client`, `who`, `ftp`, `smtp` and the tool names) are API, argument or scheme names and are unchanged.

## Fixes made by the reviewer

The six recipes touched by fixes 1 to 5 were re-verified afterwards with `build/verify.py`: 6 of 6 verified.

1. http-notice-dropped-exchanges, `dropped.cs`: a string holding "yes" or "no" was named `hasFewerExchanges`, which reads as a boolean. Renamed it to `fewerExchangesAnswer`.
2. http-tell-which-listener-was-used-from-an-agent, `which-listener.cs`: the string `wasToolError` was renamed to `toolErrorAnswer` for the same reason. `haveExchangesEnded` was renamed to `hasEveryExchangeEnded` so the boolean uses the skill's `Has` form and matches its method, `WaitForEveryExchangeToEnd`.
3. http-find-the-client-that-misbehaved-from-an-agent, `find-the-misbehaving-client.cs`: `haveExchangesEnded` was renamed to `hasEveryExchangeEnded`, as in finding 2.
4. http-reproduce-a-bug-report-from-an-agent, `reproduce.cs`: `wasFileDeletedOnUserServer` is set before the deletion and decides whether the deletion happens, so the past tense misread it. Renamed it to `shouldDeleteTheReportFirst`.
5. http-tell-which-listener-was-used-in-csharp, `assert-listener.cs`: `cameThroughAppListener` was renamed to `didComeThroughAppListener`, so the boolean reads as a question.
6. smtp-see-exactly-what-an-app-sent-in-csharp, `see-dialogue.cs`: a lambda parameter was named `record`, a contextual keyword that this file also uses to declare `SpeakerRun`. Renamed the parameter to `recordedExchange`.

## Notes, no change made

7. http-find-the-client-that-misbehaved-in-csharp, `program.cs`, and http-reproduce-a-bug-report-from-an-agent, `reproduce.cs`: some local functions have parameters or locals with the same names as top-level variables (`exchanges`, `badRequestCount`, `replayed`). C# allows this and it is correct, but a reader has to check which variable is meant. It is acceptable as written.
8. ftp-diagnose-a-refused-login-from-an-agent, `diagnose-login.cs`: `RecordedLine` uses a boolean `IsFromClient`, while the two SMTP agent programs use a `Speaker` string, "C" or "S", for the same idea. Each choice is clear on its own, so the difference is only a matter of consistency.
9. Throughout: the repeated MCP host setup is now one `StartHost` local function per program, and the `which`/`mode` arguments are now `scenario`. The rest of the code follows the skill: types are explicit where the right-hand side does not show them, there are guard clauses and early returns, LINQ chains put one operation per line, and the one-line dense expressions and nested ternaries are gone.
