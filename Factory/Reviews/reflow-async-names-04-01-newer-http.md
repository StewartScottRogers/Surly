<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-04-01-newer-http

Verdict: accept

1. http-multiplex-requests-over-http2-from-an-agent, multiplex.cs: the five local functions that return a Task gain the Async suffix (StartHostAsync, CompareParallelWithOneAfterAnotherAsync, TimeFiveFilesAsync, FetchFiveFilesAsync, ConnectionsTheServerAcceptedAsync). Each declaration and every call site is renamed. The diff changes nothing else: no output string, curl option or tool argument. FiveSmallFiles is synchronous and correctly keeps its name.
2. http-multiplex-requests-over-http2-in-csharp, multiplex.cs: WarmUpCurlApiAsync, CompareWithOneAfterAnotherAsync and FetchFileAsync are renamed in their declarations and at every call site. That includes the method group in `Enumerable.Range(1, 5).Select(FetchFileAsync)`, which still binds to `Func<int, Task<string>>`. Behaviour and output are unchanged.
3. https-fall-back-when-http3-is-missing-from-an-agent, fallback.cs: StartHostAsync, StartHttpsAsync, StartHttpsAndTftpOnOnePortNumberAsync and ReportWhatTheTftpListenerTookAsync are renamed. StartHttpsAsync is an expression-bodied function that returns a ValueTask, so the suffix fits it too. CurlCommandLine is synchronous and keeps its name. No string, exit code or retry bound changed.
4. https-fall-back-when-http3-is-missing-in-csharp, fallback.cs: StartHttpsAndTftpOnOnePortNumberAsync, WarmUpCurlApiAsync, AskForHttp3Async and ReportWhatTheTftpListenerTookAsync are renamed. NetworkOptionsFor is synchronous and keeps its name. The tuple deconstruction and the exit-code flow are untouched.
5. https-move-a-client-to-http3-from-an-agent and https-move-a-client-to-http3-in-csharp, move-to-http3.cs: StartHostAsync, FetchAndReportAsync, DidServerSeeQuicAsync, IsNewestExchangeQuicAsync, WarmUpCurlApiAsync and PrintSavedAltSvcEntriesAsync are renamed. The synchronous PrintSavedAltSvcEntry, SecondRequestVersionOptions, SecondRequestVersion and HasNewQuicExchange keep their names, which is correct. The polling loops and printed lines are unchanged.

Checks across all six recipes:

- Every Task-returning or ValueTask-returning local function now ends in Async, and no synchronous one does. No old name remains anywhere in the six programs.
- No recipe.adoc or recipe.yml names a local function. Each recipe.adoc pulls in the program through `.generated/solution.adoc`, with no line ranges, and the renames add or remove no lines. So the prose needs no change, and recipe.yml's expectations still hold, because the program prints exactly what it printed before.
- The diff leaves untouched the Surl and Curl API names (SurlServer.StartAsync, CurlClient.SendAsync, AltSvc.GetEntriesAsync, CallToolAsync), the MCP tool names, and the `#:package` lines (ModelContextProtocol.Core@2.4.0, Surly.Surl.Api@0.1.18, Surly.Curl.Api@0.4.0-preview.15). These recipes have no MSTest code.
- Against the skill: the renames make the async verb phrases clearer at each call site. Types stay explicit where a method is called, and `var` appears only beside a visible `new`. No nested ternary, golfed line or new comment was added.

No fixes were made.
