<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-03-06-managing-accounts

Verdict: accept

Scope: the 12 recipes of 03-secure-servers/06-managing-accounts. 12 programs changed, plus 1 recipe.adoc. Every program change is a rename that adds the `Async` suffix to a local function that returns `Task` or `Task<T>`, together with its call sites. No logic, literal, output string, argument, `#:package` line, `using` line or Surl/Curl/MCP API name changed. None of these recipes has MSTest code. Each recipe's `verified.yml` is newer than its program and records every case as pass on Surl 0.1.18 and Curl 0.4.0-preview.15, with no failures.

No fixes were made.

1. http-check-logins-against-ldap-from-an-agent, `ldap-logins.cs`: renamed `StartHost`, `StartServer`, `AddEntries`, `AdmitStarterStepByStep`, `PrintStarterLogins`, `PrintStarterLoginsAsTheWebServerJudgedThem`, `PrintLeaverLogins` and `FetchReport`, each to its `…Async` form. The MCP tool names (`start_server`, `add_ldap_entries`, `add_account`, `remove_account`, `get_events`) are unchanged. `recipe.adoc` names none of the old names. Accept.
2. http-check-logins-against-ldap-in-csharp, `ldap-logins.cs`: the same renames, plus `PrintLoginWithPasswordInEntryOnly` and `PrintOwnAccountLogins`. The Surl API calls (`directory.Directory.AddEntriesAsync`, `Accounts.Add`/`Remove`, `FindEvents`) are untouched. Accept.
3. http-find-who-failed-to-log-in-from-an-agent, `failed-logins.cs`: renamed `StartHost`, `Fetch`, `GetEvents` and `PrintWhereTheFirstRefusalCameFrom`. `PrintLoginsCountedFailuresFirst` is synchronous and correctly keeps its name. Accept.
4. http-rotate-a-fixed-bearer-token-from-an-agent, `rotate-token.cs`: renamed `StartHost`, `PrintRefusals`, `PrintJudgedLogins`, `ChangeTokenAccount` and `Get`. The printed labels (`add_account:`, `set_account_password:` and the rest) are unchanged. Accept.
5. http-rotate-a-fixed-bearer-token-in-csharp, `rotate-token.cs` and `recipe.adoc`: renamed `PrintRefusals`, `PrintWhereTheTokenWasRecorded`, `PrintReopeningByReset`, `PrintAnonymousLogins` and `Get`. The synchronous `PrintJudgedLogins`, `PrintNoAccountLeftWarning`, `LogContains` and `Refusal` keep their names. `recipe.adoc` now names the client `GetAsync`, which matches the program. This is the only prose that named a renamed function. Accept.
6. http-rotate-a-password-in-process, `pick-up-password.cs`: renamed `FetchReport` and `SendReportRequest`. Accept.
7. http-tell-clients-apart-by-account-from-an-agent, `who-fetched.cs`: renamed `StartHost`, `Fetch`, `WaitForEveryExchangeToEnd`, `PrintEventsForAccount`, `PrintLoginsAndWhatEachAccountFetched`, `FetchedPaths` and `Events`. Accept.
8. http-tell-clients-apart-by-account-in-csharp, `who-fetched.cs`: renamed `FetchAsEachService`, `WaitForEveryExchangeToEnd` and `Get`. Accept.
9. mqtt-grant-topics-to-a-group-from-an-agent, `program.cs`: renamed `StartHost`, `TryToStartWithBadGrant`, `RunCurl`, `Publish`, `Read` and `Kept`. Accept.
10. mqtt-grant-topics-to-a-group-in-csharp, `program.cs`: renamed `TryToStartWithBadGrants`, `TryToStart`, `Publish`, `Read`, `Subscribe` and `Kept`. The `WaitForEventAsync` that `recipe.adoc` names is Surl's `server.WaitForEventAsync`, not a renamed local, so it is still correct. Accept.
11. surl-share-one-account-file-from-an-agent, `program.cs`: renamed `StartHost`, `RunCurl` and `PrintJudgedLogins`. Accept.
12. surl-share-one-account-file-in-csharp, `program.cs`: renamed `LogInOnEveryListener`, `Try`, `FetchOverHttps`, `FetchOverFtps`, `ListMailboxesOverImaps`, `PublishOverMqtts`, `WaitForRetainedLamp`, `Send` and `Read`. The local `SendAsync` wrapper has the same name as `client.SendAsync`, but it does not shadow it, because the wrapper calls the method through `client.`. Accept.
13. Non-blocking, older than this pass: a few names in the agent recipes are nouns rather than verbs (`EventsAsync` and `FetchedPathsAsync` in item 7, `KeptAsync` in items 9 and 10), and `GetAsync` (items 4, 5 and 8) is generic. The skill prefers domain verbs such as `FindEventsAsync`, `FindFetchedPathsAsync`, `ReadKeptMessageAsync` and `FetchHelloStatusAsync`. This pass only renamed for the async convention, so these are left for a later reflow and do not block it.
