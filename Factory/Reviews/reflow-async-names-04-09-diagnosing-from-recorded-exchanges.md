<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-04-09-diagnosing-from-recorded-exchanges

Verdict: accept

1. ftp-find-what-an-upload-left-from-an-agent, `program.cs`: the only change is the `Async` suffix on six local functions (`StartHostAsync`, `RunTheUploadJobAsync`, `ListTheTargetFoldersAsync`, `CountMissingFilesAsync`, `PrintWrittenFilesAsync`) and their call sites. Nothing the program does or prints changed. `verified.yml` records every case passing.
2. http-find-a-slow-path-from-an-agent, `program.cs`: `StartHostAsync`, `WarmUpTheTransferEngineAsync`, `RunTheTestsAsync`, `WaitForEveryExchangeToEndAsync`, `GetTimingEventsAsync` and `TimeEachExchangeAsync` are renamed with their call sites. The synchronous helpers (`TimesOf`, `HeldRequestsIn`, `OpenExchangeCount`) correctly keep their names. Output is unchanged and every case is verified.
3. http-find-the-malformed-request-from-an-agent, `find-malformed.cs`: `StartHostAsync`, `RunClientAsync`, `WaitForEveryExchangeToEndAsync`, `CountEventsAsync` and `PrintRefusedRequestsAndCountMalformedAsync` are renamed. The 10 s wait and the printed lines are as before. All four cases in `verified.yml` pass.
4. http-see-what-went-through-a-proxy-from-an-agent, `list-proxy-targets.cs`: `StartHostAsync`, `RunAppRequestAsync`, `WaitForEveryExchangeToEndAsync`, `CountEventsAsync`, `PrintWhatWentThroughTheProxyAsync` and `PrintWhatTheOtherHostReceivedAsync` are renamed. `NameOfHost` and `ProxiedRequestsIn` are synchronous and keep their names. Output is unchanged.
5. http-tell-a-client-bug-from-a-fault-from-an-agent, `bug-or-fault.cs`: `StartHostAsync`, `FetchAsTheClientAsync`, `WaitForEveryExchangeToEndAsync`, `EventsOfAsync`, `JudgeEveryFailedExchangeAsync` and `PrintRemainingFaultsAsync` are renamed. `VerdictOn` is synchronous and keeps its name. Output is unchanged.

Across all five recipes:

- No async local function is left without the `Async` suffix, and no synchronous one gained it.
- Surl and Curl tool names (`start_server`, `get_events`, `get_exchanges`, `list_faults`, `curl`, ...) are untouched. So is `CallToolAsync`, and so is `#:package ModelContextProtocol.Core@2.4.0`. These programs have no MSTest.
- `recipe.adoc` names none of the renamed functions. It takes the code in through `.generated/solution.adoc`, so no prose needed changing.
- The `mcp.json` files show as modified only because their line endings changed (CRLF). Their content is identical. That is outside this reflow, and they were left alone.
- The rest of each program already met the skill before this reflow: explicit types, guard clauses, and `Is`/`Has`/`Should` booleans. The diff does not touch it.

No fixes were made.
