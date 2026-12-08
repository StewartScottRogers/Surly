<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-04-05-testing-how-a-client-copes

Verdict: accept with fixes

Scope: the 17 recipes of part 04, chapter 05. 17 C# programs changed, 262 lines in, 262 out. Every change gives a local async function the `Async` suffix and updates its call sites. Nothing else changed.

1. All recipes, every `*.cs`: each `async Task` and `async Task<T>` local function now ends in `Async`, including the nested ones in `smtp-answer-try-later-in-csharp/try-later.cs` (inside `RunTheTestAsync`). None was missed. Synchronous helpers keep their names: `Describe`, `ParseAnswer`, `PrintWhatTheClientGot`, `PrintEveryLoginJudged` (sftp in-csharp), `IsFailure`, `DescribeEntry`, `ServerArguments` and `AddTheStartingRule`. That matches the skill.
2. All recipes: behaviour and output are unchanged. The renamed identifiers never appear in a string literal, a `Console.Write` text, a tool name or a curl argument. The order of calls, the arguments and the return values are the same as before. `recipe.yml` expectations do not name any program function, so they still hold.
3. All recipes: Surl and Curl API names are untouched: `CallToolAsync`, `SendAsync`, `StartAsync`, `Faults.Add` and `Remove`, `FindEvents`, `Mail.*Async`, `McpClient.CreateAsync`. No `#:package` or `#:sdk` line changed. There are no MSTest files in these recipes, and none changed. Only `.cs` files differ.
4. All recipes, `recipe.adoc`: no adoc names a renamed function, old or new. The only hit for an old name is "552 Upload exceeds the size limit", which is the server's reply text and not the program's `Upload`. Nothing in the prose needs updating.
5. imap-fail-one-command-from-an-agent, `fail-a-fetch.cs`: **fixed.** The mechanical rename made `FetchAs` into `FetchAsAsync`, which reads as a stutter and hides the meaning "as an account". Renamed to `FetchAsAccountAsync`: the definition and all 17 call sites, 18 occurrences in total. This program is the only file that uses the name, and neither its adoc nor its yml mentions it. Behaviour is unchanged.
6. http-retry-through-a-busy-server-in-csharp, `busy.cs`, and imap-fail-one-command-in-csharp, `fail-a-fetch.cs`: no finding. `FetchAsync`, `ReadAsync` and `TryReadAsync` are local functions and do not clash with any Curl API member.
