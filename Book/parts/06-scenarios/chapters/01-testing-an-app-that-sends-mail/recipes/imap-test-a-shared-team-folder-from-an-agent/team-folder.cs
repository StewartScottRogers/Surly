// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a shared team folder: surl-mcp runs a mail server that shares Shared/team between
// ann and bob, curl-mcp's curl tool appends, reads, flags and searches as the members, and
// surl-mcp's tools show what the store holds.
// Run: dotnet run team-folder.cs -- <case>
//   test        append as ann, flag as bob, search as ann, then read the store (the default)
//   non-member  carol, who is not a member, tries to read the folder
//   seed        the agent seeds mail for team@example.com
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "test";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// IMAP on a free port for example.com: three mailboxes, and a folder team shared by ann and bob.
string[] serverArguments =
[
    "--mail-domain", "example.com",
    "--mailbox", "ann@example.com:annpass",
    "--mailbox", "bob@example.com:bobpass",
    "--mailbox", "carol@example.com:carolpass",
    "--shared-folder", "team=ann@example.com,bob@example.com",
];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string teamFolderUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "Shared/team";

if (scenario == "seed")
{
    await TrySeedingTheTeamAddressAsync();
    return 1;
}

// Ann appends notice.eml from this folder: -T on an IMAP URL is an APPEND.
JsonElement appended = await CurlAsync("-u", "ann@example.com:annpass", "-T", "notice.eml", teamFolderUrl);
Console.WriteLine($"ann appends: curl exit {appended.GetProperty("exitCode")}");

if (scenario == "non-member")
{
    await ShowCarolIsKeptOutAsync();
    return 1;
}

// Bob reads it and flags it; Ann searches for flagged mail in the same folder.
JsonElement bobRead = await CurlAsync("-u", "bob@example.com:bobpass", teamFolderUrl + ";UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)");
Console.WriteLine($"bob reads: {StandardOutput(bobRead)}");
JsonElement bobFlagged = await CurlAsync("-u", "bob@example.com:bobpass", "-X", @"STORE 1 +FLAGS (\Flagged)", teamFolderUrl);
Console.WriteLine($"bob flags: {StandardOutput(bobFlagged)}");
JsonElement annSearched = await CurlAsync("-u", "ann@example.com:annpass", teamFolderUrl + "?FLAGGED");
string searchResult = StandardOutput(annSearched);
Console.WriteLine($"ann searches: {searchResult}");

await ShowWhatTheStoreHoldsAsync();
bool didAnnFindTheFlaggedNotice = searchResult == "* SEARCH 1";
return didAnnFindTheFlaggedNotice ? 0 : 1;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// The folder has no address, so seed_mail cannot reach it.
async Task TrySeedingTheTeamAddressAsync()
{
    CallToolResult seeded = await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = "team@example.com",
        ["message"] = File.ReadAllText("notice.eml"),
    });
    bool wasRefused = seeded.IsError == true;
    string answer = seeded.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"seed_mail: error {wasRefused}, {answer}");
}

async Task ShowCarolIsKeptOutAsync()
{
    JsonElement carolRead = await CurlAsync("-u", "carol@example.com:carolpass", teamFolderUrl + ";UID=1");
    string curlError = carolRead.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"carol reads: curl exit {carolRead.GetProperty("exitCode")}, {curlError}");

    foreach (string owner in new[] { "ann@example.com", "carol@example.com" })
    {
        IEnumerable<string?> mailboxNames = await MailboxNamesOfAsync(owner);
        Console.WriteLine($"list_mailboxes {owner}: {string.Join(", ", mailboxNames)}");
    }
}

async Task<IEnumerable<string?>> MailboxNamesOfAsync(string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
    });
    return listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Select(mailbox => mailbox.GetProperty("name").GetString());
}

// The store, read without a client: Ann's view of the folder lists the message and its flags.
async Task ShowWhatTheStoreHoldsAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "Shared/team",
    });
    JsonElement firstMessage = listed.StructuredContent!.Value.GetProperty("messages")[0];
    IEnumerable<string?> flags = firstMessage
        .GetProperty("flags")
        .EnumerateArray()
        .Select(flag => flag.GetString());
    Console.WriteLine($"list_messages: uid {firstMessage.GetProperty("uid")}, flags {string.Join(" ", flags)}");
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = arguments.Prepend("-sS").ToArray(),
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// What curl printed, without the line ends.
static string StandardOutput(JsonElement curlAnswer)
{
    return curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}
