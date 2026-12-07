<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-01-05-serving-and-fetching-from-an-agent

Verdict: accept with fixes

I read all 18 changed programs against their HEAD versions, line by line, and compared each one's output and exit codes with recipe.yml. No program changes what it calls, the order of its tool calls, what it prints, or its exit code. The `#:package ModelContextProtocol.Core@2.4.0` lines are unchanged. Every Surl and Curl tool name (`start_server`, `get_exchanges`, `list_servers`, `list_files`, `read_file`, `stop_server`, `transfer`, `curl`, `build_url`, `parse_url`, `version`) is unchanged, and so is every JSON field name. No MSTest code is in scope. Every recipe has a fresh `verified.yml` from the author's run.

## Fixes made by this review

1. **http-run-curl-from-an-agent, recipe.adoc**: the Discussion said the program "keeps in `url`" the first `bound_urls` entry. run-curl.cs now calls it `serverUrl`, so the prose now says `serverUrl`. The author renamed the same sentence in http-see-what-the-client-sent-from-an-agent and http-stop-a-server-from-an-agent but missed this one.
2. **ftp-download-anonymously-from-an-agent, fetch-ftp.cs**: `var waited = Stopwatch.StartNew();` is now `Stopwatch waited = Stopwatch.StartNew();`. The skill allows `var` only when the right-hand side is a constructor. The other recipes in the chapter already use the explicit form.
3. **http-build-a-url-from-parts-from-an-agent, build-url.cs**: the same `var waited` change.
4. **http-choose-the-http-version-from-an-agent, choose-version.cs**: the same `var waited` change.

## Checks, recipe by recipe

5. **dict-look-up-a-word-from-an-agent, look-up.cs**: `what` became `dictPath`, and `YesOrNo` and `ReadJsonAnswer` are new helpers. The output lines and their order are unchanged.
6. **ftp-download-anonymously-from-an-agent, fetch-ftp.cs**: `RecordedAsync(ready, after)` became `ReadSettledRecordAsync`, with `EndsWithReply` built in and `after_exchange_id` fixed at 0, the only value ever passed. The old `for (…; …; await Task.Delay(100))` loop became a `while` loop with the delay at the end of the body, which gives the same polling. The `using System.Text` it dropped was unused. The `transfer` branch now uses a guard clause and still prints the same text for both outcomes.
7. **http-build-a-url-from-parts-from-an-agent, build-url.cs**: `DescribeUrlParts` and `ChooseFlags` give the same dictionary as before. `scheme` is still present as null for `no-scheme`, and `flags` is still absent for scenarios with no flags. The fetch is still reported before the record is polled.
8. **http-choose-the-http-version-from-an-agent, choose-version.cs**: the same three options in the same order, and the same request-line decoding (text or base64).
9. **http-compare-the-transfer-and-curl-tools-from-an-agent, compare-tools.cs**: `Quote` and `Shown` became `QuoteContent` and `QuoteOnOneLine`. The `save` path still deletes the old file and passes the same relative `-o downloads/hello.txt`.
10. **http-explain-a-405-from-an-agent, program.cs**: `Explain` keeps the switch arms in the same order. The string concatenation in the 405 arm became interpolation, with identical text. `read_file` still runs only on 201 or 204, and the exit code is unchanged.
11. **http-list-a-servers-files-from-an-agent, list.cs**: the paging loop now stops on `!has_more || afterName is null`, which matches the old `do … while`.
12. **http-parse-a-url-before-fetching-from-an-agent, check-url.cs**: the nested ternary verdict became guard clauses, checked in the same order. `JudgeParsedUrl` both prints the parts line and returns the verdict, and its comment says so.
13. **http-read-a-file-back-from-an-agent, read-back.cs**: the byte and Content-Type comparisons are unchanged.
14. **http-run-curl-from-an-agent, run-curl.cs**: the `PrintStream` and `PrintFailure` output is identical to the old inline code, null cases included.
15. **http-see-what-the-client-sent-from-an-agent, read-exchanges.cs**: `BuildExchangeQuery` sets the same keys for each scenario, and the wait condition is unchanged. recipe.adoc was renamed correctly (`serverId`, `serverUrl`).
16. **http-serve-and-fetch-from-an-agent, serve-and-fetch.cs**: `StructuredContent?.TryGetProperty(…) == true` became `is JsonElement refusal && …`, which is the same test.
17. **http-stop-a-server-from-an-agent, stop-server.cs**: the default scenario now maps to `null` and exits 0, as the old `default: return 0` did. recipe.adoc was renamed correctly.
18. **surl-check-what-curl-supports-from-an-agent, check-support.cs**: `extended` became `extendedProtocols`. The printed booleans are unchanged.
19. **surl-recover-from-a-refused-start-from-an-agent, program.cs**: `DescribeFix` and `ApplyFix` split out the old two switches. `ApplyFix` returns the listen URL instead of assigning a captured local.
20. **surl-stop-every-server-from-an-agent, stop-every-server.cs**: the `Call` wrapper became named tool helpers, and `CanBindAgainAsync` still stops each probe server.
21. **tftp-download-a-file-from-an-agent, fetch-tftp.cs** and **ws-receive-a-file-from-an-agent, program.cs**: the same pattern as the others. `areBothInTheSameEncoding = isOutputBase64 != isFileText` is correct, because both being base64 or both being text makes it true.

## Left as they are (style only, not worth sending back)

22. Several programs still inline `(x ? "yes" : "no")` while others in the chapter use a `YesOrNo` helper. This is a single, non-nested ternary, so the skill allows it.
23. The three programs that call `get_exchanges` each carry their own copy of the polling helper, under three different names (`ReadSettledRecordAsync`, `ReadSettledExchangesAsync`, `WaitUntilRecordedAsync`). Each recipe is a single file that stands alone, so the copies are expected. One name across the book would read better on a later pass.
