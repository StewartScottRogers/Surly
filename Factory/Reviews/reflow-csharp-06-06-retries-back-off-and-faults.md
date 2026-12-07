<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-06-retries-back-off-and-faults

Verdict: accept

Scope: the 24 changed programs in `Book/parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes`, read diff by diff against HEAD. Every recipe has a `verified.yml` with `status: verified` that is newer than its rewritten program, so the recipe.yml expectations were checked on the new code.

What was checked, and held, in all 24:

- No `#:package` or `#:` line changed. The only `using` lines added are `System.Security.Cryptography` and `System.Text.RegularExpressions`, in the two clean-close-or-reset recipes. They replace names that were fully qualified inline before.
- Surl and Curl API names (`SurlServer`, `SurlFault`, `CurlClient`, `CurlException`, `CurlCode`, the MCP tool names and their argument keys) are unchanged. No recipe in this chapter uses MSTest.
- The printed text is the same. A comparison of every string literal before and after shows only interpolation holes renamed or lifted into named locals, and no change to literal text. Loops that were rewritten keep their exit conditions:
  - `retries == allowed` became `retries < allowedRetries`, `ShouldRetry` or `ShouldGiveUp`.
  - The exchange-count sum became `startedCount == endedCount`.
  - `count < 2 && waited < 100` became a bounded poll that returns early.
- Nothing ran in a different order. Clocks still start after the warm-up and after the faults are added. Clients are still disposed per attempt. Each `Console.Write` still leaves its line open for the caller to end.
- `recipe.adoc` names nothing the programs renamed. Every identifier removed by the diff was searched for in backticks in its recipe's `recipe.adoc`. The only hit is the `<url>` placeholder in `drop;listener=<url>;after-bytes=1000000` (http-tell-a-clean-close-from-a-reset-from-an-agent), which is prose and still correct.

Findings (none blocks; no fixes made, because an edit would make every `verified.yml` older than its program):

1. smtp-fail-delivery-for-one-recipient, `fail-one.cs`: the `"two"` arm of the `recipients` switch was dropped because it matched the default arm. The output is the same. Noted because it is the only rewrite that removed a case rather than renaming one.
2. http-give-up-within-a-time-budget-from-an-agent, `budget.cs`, and http-retry-a-flaky-endpoint-from-an-agent, `flaky.cs`: these keep the helper name `Answer`, while the other agent programs in the chapter renamed it to `ParseToolAnswer` or `ParseTextAnswer`. Both names are themselves inconsistent. This is a nit for a later pass, not a reason to send the recipes back.
3. http-tune-a-retry-policy-by-experiment, `tune.cs`, `RunTrial`: the `policyArguments` collection expression is one line of about 170 characters. The skill favours one item or group per line, as the SMTP programs in this chapter now do.
4. Several new booleans read as statements rather than `Is`/`Has`/`Can`/`Should` questions. Examples: `tookAtLeastTheLimit` and `tookLessThanTwentySeconds` (http-catch-a-hook-that-runs-too-long, `program.cs`), `doStartTimesIncrease` and `areAllOnHello` (http-assert-a-clients-back-off-schedule, `program.cs`), `didEveryOrderArriveOnce` (smtp-chaos-test-a-mail-sender, `chaos.cs`). Each reads as a yes/no question in context, so this is a nit.
5. http-tell-transient-from-permanent-errors-from-an-agent, `retry-policy.cs`, `HaveAllExchangesEnded`: this replaces the old +1/−1 sum with `startedCount == endedCount`, where `endedCount = events.Length - startedCount`. It is equivalent only because the query asks for `exchange_started` and `exchange_ended` alone. The code is correct; this note records why.
