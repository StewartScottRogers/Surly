<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-08-routing-mail-for-a-domain

Verdict: accept with fixes

Scope: the 18 programs (`*.cs`) of the nine chapter 8 recipe pairs, read diff by diff against the human-readable-csharp skill, the recipe's `recipe.yml` expectations and its `recipe.adoc`. Only `.cs` files changed in content; the `mcp.json` files show as modified but `git diff` shows no change in them, so only their line endings differ. Every `verified.yml` was written after its program's last edit (programs 19:47 to 20:19, verifications 20:56 to 21:01), and every case passes on Windows. No `#:package` line changed, no Surl or Curl API name changed, and nothing uses a test framework, so MSTest does not come up. The only new `using` is `System.Diagnostics` in smtp-serve-two-mail-domains-in-csharp, for the `Stopwatch` that was written out in full before.

1. **Fix: imap-enforce-a-mailbox-quota-in-csharp, `full-mailbox.cs`.** `await using var server = await SurlServer.StartAsync(options);` hid the type behind a method call (skill rule 2). Changed to `await using SurlServer server = ...`. Only the declared type changed, and the type is the same one already declared for this call in `send-minutes.cs`. I did not re-run the recipe.
2. **Fix: pop3-limit-a-mailbox-to-imap-in-csharp, `imap-only.cs`.** The same `await using var server` change, made the same way.
3. **Behaviour checked, all recipes.** Output order and values are the same in every program. The spots most likely to have changed were checked one by one:
   - The bounded waits keep their exact bounds: the 100-try, 100 ms log poll in the CSV recipe; the 50 ms Stopwatch loops in serve-brands; the 10 s and 1 s `wait_for_event` calls.
   - The `lastSequence` updates still happen after the curl call and before the answer is formatted.
   - Every case keeps its exit code:
     - the `elsewhere` case in smtp-forward-mail-with-an-alias-in-csharp still prints its two lines and returns 0;
     - `TryStartWithZeroQuotaAsync` still returns 1 with the same line;
     - `SendAsAppAsync` returning false still makes the program return 1.
   - `SmtpTrace.Hear` keeps the original `if / else if` order, so a 235 reply after a RCPT TO is still logged as the login line.
   - The `-s -S` prefix is now a collection expression, `["-s", "-S", .. arguments]`. It gives the same argument order as the old `Prepend("-S").Prepend("-s")`.
4. **Names in prose, all recipes.** No `recipe.adoc` names a program-local identifier the rewrite removed. The old `Send`, `Imap`, `Count`, `Curl`, `Out`, `Said`, `Landed`, `Delivered`, `Hear`, `mode`, `which`, `id` and `log` were never named in prose. The prose names API members (`server.Mail`, `CustomRequest`, `FindEvents`), tool and JSON names (`start_server`, `lines`, `exit_code`), and scheme values (`pop3`, `imap`). All of these are unchanged. I checked this mechanically: every backticked name in each `recipe.adoc` was looked for in its program. The names not found were all one of four kinds:

   - error codes and their values: `FailedInit`, `LoginDenied`, `WeirdServerReply`, `SendError`, `QuotaExceeded`, `CouldNotReadFile`;
   - protocol words: `APPEND`, `SEARCH`, `RCPT`, `INBOX`, `Received`;
   - JSON fields: `standardOutput`, `standardError`;
   - API types the programs reach without naming: `SurlServerMail`, `SurlExchangeRecord`.

   None of them is a name the rewrite removed.
5. **Note, not fixed: smtp-forward-mail-with-an-alias-from-an-agent, `forward-mail.cs`.** `PrintThirdDeliveryTimeoutAsync` builds its own `wait_for_event` call instead of reusing `WaitForStoreChangeAsync`, because it also needs `IsError` from the `CallToolResult`. That is acceptable. Making `WaitForStoreChangeAsync` return the whole result would remove the duplicate, but it would change two call sites for little gain.
6. **Note, not fixed: smtp-serve-two-mail-domains-from-an-agent, `serve-brands.cs`.** The five one-line `case` arms that call `DescribeCurlOutcome(await RunCurlAsync(curl, ...))` with nine to twelve curl arguments are long. They are still one call per line, and splitting them would only add noise, so they stay as they are.
7. **Note, not fixed: the from-an-agent programs.** Each agent program names the `start_server` structured content `JsonElement server`. It reads well enough next to `serverId`, so it was left as it is.
