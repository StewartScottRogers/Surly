<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-02-standing-up-a-test-environment

Verdict: accept

I read all 15 changed programs line by line against the human-readable-csharp skill and against the earlier code. For each one I checked that it makes the same calls in the same order and prints the same lines in the same order, with the same exit codes. Every recipe's `verified.yml` says `status: verified` and is newer than its `.cs` file, so the rewritten programs compile and pass every case in recipe.yml. The diff adds or removes no `#:package` lines and no MSTest code. Surl and Curl API names, MCP tool names and tool argument keys (`server_id`, `arguments`, `stdin`, and so on) are unchanged. No source tags (`tag::`/`end::`) were moved. Every name a recipe.adoc gives in backticks still exists in its program (for example `RunApp`, `PlaceOrder`, `ShopApp`, `ServerFixture.StartAsync`, `ResetAsync`). The adoc mentions of `arguments` and `stdin` are tool parameter names, not the renamed C# locals. I made no fixes: editing the code would have made the fresh verification out of date, and nothing below needs it.

## Findings

1. All recipes: `mode`/`which` is now `scenario`, `here` is now `workingFolder`, and the copied `McpClient.CreateAsync(new StdioClientTransport(...))` blocks are now one `StartHost(command, rootVariable)`. Host names, environment variables and start order (surl first, then curl) are unchanged. Accepted.
2. http-wait-for-an-apps-background-work, `background-work.cs`: the warm-up, `WaitForBoth`, `ReportHowTheWaitEnded` and `ShowWhatTheServerRecorded` print the upload line then the mail line, as the earlier `foreach` did. The mail body is built with concatenation instead of a nested interpolation; the text is the same. Accepted.
3. smtp-wait-for-an-apps-mail, `wait-for-mail.cs`: in `ReportTheTimeout`, the earlier `if (which == "too-late")` is now an early return, and the order (print, await the app, second wait) is kept. Accepted.
4. surl-add-an-account-per-test, `account-per-test.cs`: `Imap` now always takes the client. The earlier `on ?? client` default is gone and each call passes the client it used before. Accepted.
5. surl-build-an-environment-from-a-spec, `build-from-spec.cs`: comment "1a." is now on `StopEveryStartedServer`. recipe.adoc does not refer to "1a". Accepted.
6. surl-clean-up-leftover-servers, `clean-up.cs`, `Fetch`: an `if`/`else` replaced the ternary. A guard clause with an early return would fit the skill better. Nit, left as is.
7. surl-clean-up-leftover-servers, `clean-up.cs`: `serverNumber` names a loop counter that is never read. `i` is the standard loop name the skill allows. Nit, left as is.
8. surl-run-beside-a-web-application-factory, `program.cs`: the `/rates` and `/signup` lambdas are now the static methods `PassOnTheRates` and `MailAWelcome`. Minimal-API binding still works, since all four cases pass. Accepted.
9. surl-host-a-whole-environment-in-process and surl-stand-up-mail-files-and-messages-in-csharp: `Got`/`Want` are now `Actual`/`Expected` and `kept` is now `retained`. Printed text is unchanged ("want ..."). The retained-message read still happens before the file and key reads, as before. Accepted.
10. Old lines the rewrite did not touch still use `var` with a method call on the right: `var clock = Stopwatch.StartNew()` (background-work, wait-for-mail), `await using var server = await SurlServer.StartAsync(...)` (background-work, stand-up-mail-files-and-messages-in-csharp), and `await using var surl = ...` (web-application-factory). The skill asks for explicit types there. Nit, left for a later pass.
