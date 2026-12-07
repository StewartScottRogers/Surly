<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-07-moving-a-client-to-another-protocol

Verdict: accept with fixes

Scope: the 18 changed programs in `Book/parts/06-scenarios/chapters/07-moving-a-client-to-another-protocol/recipes`, read diff by diff against HEAD. Every one of the 18 recipes has a `verified.yml` with `status: verified` that is newer than its rewritten program. That means the recipe.yml expectations were checked against the new code. The six hub folders (no `.cs`) are out of scope.

What was checked, and held, in all 18:

- No `#:package`, `#:` or `using` directive changed. No recipe in this chapter uses MSTest.
- The Surl and Curl API names are unchanged, and so are the MCP tool names and their argument keys and the string literals that reach a server or curl. A set comparison of every `Surl*`, `Curl*` and `Mcp*` identifier and every lower-case string key, before and after, shows only local helpers renamed (`Curl` to `RunCurl`, `Call` to `CallTool`). It also shows two local types added: `SftpTrial` and `CurlRun`.
- The printed text is the same. Rewritten branches keep their output and their order:
  - `nightly.cs`: the `password`/`plaintext` fall-through became two arms.
  - `move-to-https.cs` (in-csharp): `no-certificate` became `IsRefusedWithoutCertificate`, which still falls through if the start succeeds.
  - `plan-move.cs`: the top-level flow became `RunTheOldFtpJob`, `ReadCommandsTheJobUsed` and `TryEachOverSftp`, and the per-exchange print and the RNTO skip stay where they were.
  - `mqtt-move-a-device-to-mqtt5-in-csharp`: the `"none"` password sentinel became `null`, and both send no login.
  - Clients disposed in `using` blocks are now disposed at the end of their methods, still before the code that waits on the server.
- `recipe.adoc` names nothing the programs renamed. Every backticked identifier in each `recipe.adoc` was checked against the old and new program. The only real hit is fixed below. The three `server.FindEvents` hits are false: the call is now split across lines and is still made on `server`.

Fixes made:

1. ftp-move-a-client-to-sftp-in-csharp, `recipe.adoc`: `SurlAccount("alice", "s3cret")` became `SurlAccount("alice", RightPassword)`, where `RightPassword` is `"s3cret"`. That is what `move.cs` now calls it. The program was not touched, so `verified.yml` still holds.

Findings (none blocks; nits for a later pass):

2. http-move-a-client-to-https-in-csharp, `move-to-https.cs`, `IsRefusedWithoutCertificate`: a method named as a question prints the `SurlServerStartException` line, and it is called inside an `if` condition. A reader of `if (step == "no-certificate" && await IsRefusedWithoutCertificate())` does not expect output from it. `ReportStartWithoutCertificate` followed by `return 0`, as the agent version has it, would read more plainly.
3. http-move-uploads-to-s3-from-an-agent, `uploads.cs`: the local `record CurlRun` carries the `Curl` prefix of the Curl.Api types, so a reader may take it for one. A name such as `CurlToolRun` or `CommandResult` would avoid that.
4. Several new booleans start with `Does`/`Do` rather than the skill's `Is`/`Has`/`Can`/`Should`. These are `doesPortSendUserAgent`, `doesPortSendMethod` and `doesPortSendBody` (http-check-a-ported-client-matches, `program.cs`), `doEventsHoldAPassword` (http-move-logins-from-basic-to-digest-from-an-agent, `logins.cs`) and `DoesLogHoldAPassword` (http-move-logins-from-basic-to-digest-in-csharp, `logins.cs`). Each reads as a question in context.
5. http-move-logins-from-basic-to-digest-from-an-agent, `logins.cs`, `CompareTheTwoClients`: the password check uses the literals `"b1lling"` and `"s3arch"`, while the program now holds them only inside `BillingLogin` and `SearchLogin`. The C# twin uses its `BillingPassword`/`SearchPassword` constants. The behaviour is the same; this is a consistency nit.
6. Long lines remain where the skill would split them:
   - ftp-plan-a-move-from-recorded-traffic, `plan-move.cs`: the eight `DescribeSftpTrials` entries, up to about 170 characters each.
   - http-run-old-and-new-clients-side-by-side, `program.cs`, `RunNewClient`: the GET `SendAsync` line.
   - ftp-move-a-client-to-sftp-from-an-agent, `move.cs`: the `surlArguments` initialiser.
