<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-01-04-serving-and-fetching-from-csharp

Verdict: accept with fixes

Scope: the 22 programs below, read against the human-readable-csharp skill, the old versions (`git diff`), each recipe.yml's expectations and recipe.adoc. Only `*.cs` files changed in this chapter: no recipe.adoc, recipe.yml, run script or verified.yml was touched. No `#:package` line, Surl or Curl API name, or MSTest usage changed. Every recipe.adoc names only API types and members (`SurlServer.StopAsync`, `CurlClient.SendAsync`, `SurlExitCode`, and so on), never a program local, so none of the renames leaves the prose stale. Every `verified.yml` reads `status: verified` with no failure, but none was rewritten, so the verification predates this reflow. These findings come from reading the code. The programs were not run again in this review.

1. gopher-fetch-a-menu-in-csharp, `fetch-menu.cs`. **Fixed.** The old comment above the menu test ended "Anything else is the bytes of a file." The reflow moved the menu format onto `PrintMenu` and dropped that sentence, which left the `else { Console.Write(reply); }` branch unexplained. Restored as a one-line comment above `bool isMenu`. Otherwise accept: `listings`, `paths`, `Fetch` and `WaitForEndsAsync` became `shouldListDirectories`, `gopherPaths`, `FetchAsync` and `WaitForEveryExchangeToEndAsync`, and the menu line (`type {t}: {display} -> '{selector}' on {host}:{port|<bound>}`) is unchanged.

2. http-cancel-a-download-midway, `program.cs`. Accept. `FileSize` and `BytesWanted` keep their values (64 MiB and 1 MiB) and are now written in terms of `OneMebibyte`. The read loop, the cancel-then-read-on order, the disposal, the 20 s check, the 50 × 100 ms wait for `ExchangeEnded`, the "under 16 MiB of 64 MiB" threshold and every printed line are unchanged. The static local functions use only constants, which C# allows.

3. http-plug-curl-into-httpclient, `program.cs`. Accept. `FetchAsync` was a closure over `which` and is now `static`, taking `shouldEnsureSuccess`. The timeout case passes `false`, which is what `which == "missing"` gave it before. The result string builds the same text in two parts. `ShowTimeoutAsync` and `DescribeNewestRequestAsync` print the same lines as before. `exchangesBefore` is now read only outside the timeout case, which never used it.

4. http-stream-a-large-download-to-disk, `stream-to-disk.cs`. Accept. `most`/`Measure()` became a small `PeakMemory` class, and the file writing and both copy paths became static methods. The sizes, seed, measurement points (first read, then every 8 MiB) and output lines are unchanged. Nit, left as is: the 1 MiB `block` used to stay a top-level local and is now collectable before the baseline reading. This lowers the baseline and the peak alike, so it cannot push "under 16 MiB" over the line.

5. http-stop-a-server-and-read-its-exit-code, `stop.cs`. Accept. `Fetch` captured `url` and the `folder` case reassigned it. `FetchAsync` is now static and the URL is passed in, so the `folder` case passes the new server's URL directly. The output and exit code are the same.

6. http-catch-a-refused-start, `start.cs`. Accept. The `left-bound` case moved out of the switch into `ShowRefusedStartLeavesNothingBoundAsync`, which runs before the switch is reached. Before the reflow, `first` was null for that case anyway, so nothing is started earlier or later than before. `FindFreePort` holds the old probe code. Exit codes 0/2/100 and the other cases are untouched.

7. http-record-what-the-client-sent, `record.cs`; surl-read-the-server-log-in-process, `read-the-log.cs`; http-serve-and-fetch-in-process, `serve-and-fetch.cs`. Accept. Each now moves its client (and, for read-the-log, its server) into a method with `await using`. The disposal order (body, then client, then server) and its timing relative to the printed lines and the log read are the same as in the old `await using (...) { }` blocks.

8. http-set-client-defaults-once, `client-defaults.cs`. Accept. `passed &=` became an explicit `if` that clears `hasEveryRequestCarriedDefault`, and `++count` became a separate increment. The output and the exit code 0/1 are the same. The three-heads wait moved to `ReadThreeRequestHeadsAsync` with a named `CountRequestHeads`.

9. http-report-download-progress, `program.cs`. Accept. `NeverWentBack &= Count == 1 || now >= last` became an `if (hasGoneBack)` with `hasGoneBack = !isFirstReport && now < last`, which is the same logic. The quarter condition moved into `HasPassedNextQuarter`, together with its comment about a total of 0.

10. The other 11 programs are accepted as they are. Each was checked for unchanged output and the skill's points (domain names, `var` only beside `new`, explicit types elsewhere, guard clauses, LINQ one step per line, comments only for why):
    - dict-look-up-a-word-in-csharp, `look-up.cs`
    - ftp-download-with-curl-api, `download.cs`
    - http-choose-the-http-version-in-csharp, `choose-version.cs`
    - http-fetch-from-a-surl-process, `fetch.cs`
    - http-run-two-servers-in-one-program, `two-servers.cs`
    - http-serve-a-folder-from-disk-in-process, `serve-folder.cs`
    - http-serve-files-from-memory, `serve-memory.cs`
    - http-show-the-response-headers-in-csharp, `show-headers.cs`
    - http-turn-a-404-into-an-exception, `fetch-or-throw.cs`
    - surl-pass-any-option-through-in-process, `pass-through.cs`
    - ws-receive-a-message-with-curl-api, `program.cs`

    In fetch-or-throw, `stopped` still fetches `report.csv` after the stop. In pass-through, `Send` was renamed `SendAsync`; it is a program-local helper, not the Curl API, and recipe.adoc does not name it.

11. Nits, left as is:
    - http-run-two-servers-in-one-program, `two-servers.cs`: the tuple element names `Name`/`Server` are never used, because the loop deconstructs into `serviceName`/`service`.
    - ws-receive-a-message-with-curl-api, `program.cs`: `PrintLastFrameServerReceivedAsync` keeps a `for` loop with the event check in its condition. The sibling programs use a `while` with a named check (`HasExchangeStillOpen`), and that form would read more evenly.
