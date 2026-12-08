// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// After a run, an agent lists the mail left on a surl-mcp server, deletes it over POP3 with
// curl-mcp's curl tool, and checks every mailbox is empty, in the store and over IMAP.
// Run: dotnet run empty-mailboxes.cs -- <case>
//   empty           delete everything over POP3 (the default)
//   wrong-password  delete ann's mail with the wrong password
//   reset           reset_server instead of POP3
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "empty";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// POP3 and IMAP on free ports over one mail store: example.com, two mailboxes.
var passwords = new Dictionary<string, string>
{
    ["ann@example.com"] = "annpass",
    ["bob@example.com"] = "bobpass",
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "pop3://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "ann@example.com:annpass", "--mailbox", "bob@example.com:bobpass" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string pop3Url = startedServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

// The run: it left two messages for ann and one for bob.
foreach (string recipient in new[] { "ann@example.com", "ann@example.com", "bob@example.com" })
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = recipient,
        ["message"] = "Subject: Welcome\r\n\r\nThanks for signing up.\r\n",
    });
}

// What is left, mailbox by mailbox.
Dictionary<string, int> messagesLeft = await MessageCountsAsync();
PrintCounts("left", messagesLeft);
HashSet<string> emptiedOwners = [];

if (scenario == "reset")
{
    await ResetTheWholeServerAsync();
}
else
{
    await DeleteEverythingOverPop3Async();
}

// The check: every mailbox empty in the store, and ann's INBOX empty to an IMAP client too.
// The server commits the deletes as each POP3 session ends, so the agent reads again until the
// emptied mailboxes show it, for at most 10 s.
Dictionary<string, int> messagesAfter = await MessageCountsAsync();
DateTime deadline = DateTime.UtcNow.AddSeconds(10);
while (IsADeleteStillUncommitted(messagesAfter) && DateTime.UtcNow < deadline)
{
    await Task.Delay(100);
    messagesAfter = await MessageCountsAsync();
}

PrintCounts("after", messagesAfter);
await PrintAnnsInboxOverImapAsync();

bool isEveryMailboxEmpty = messagesAfter.Values.All(count => count == 0);
return isEveryMailboxEmpty ? 0 : 1;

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

// The whole server back to its state at start, which had no mail.
async Task ResetTheWholeServerAsync()
{
    CallToolResult reset = await surl.CallToolAsync("reset_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    string toolErrorAnswer = reset.IsError == true ? "yes" : "no";
    Console.WriteLine($"reset_server: tool error {toolErrorAnswer}");
}

// Over POP3, one session per mailbox: DELE each message number, then QUIT commits them.
async Task DeleteEverythingOverPop3Async()
{
    foreach ((string owner, int count) in messagesLeft.Where(pair => pair.Value > 0))
    {
        await DeleteMailboxOverPop3Async(owner, count);
    }
}

async Task DeleteMailboxOverPop3Async(string owner, int messageCount)
{
    bool shouldUseWrongPassword = scenario == "wrong-password" && owner == "ann@example.com";
    string password = shouldUseWrongPassword ? "wrong" : passwords[owner];
    List<string> arguments = DeleteArguments(owner, password, messageCount);

    CallToolResult deleted = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    using JsonDocument answer = JsonDocument.Parse(deleted.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement exitCode = answer.RootElement.GetProperty("exitCode");
    string curlError = answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string errorSuffix = curlError == "" ? "" : $", {curlError}";
    Console.WriteLine($"DELE 1 to {messageCount} for {owner}: curl exit {exitCode}{errorSuffix}");

    if (exitCode.GetInt32() == 0)
    {
        emptiedOwners.Add(owner);
    }
}

// One transfer per message, joined by --next so they share a single POP3 session.
List<string> DeleteArguments(string owner, string password, int messageCount)
{
    List<string> arguments = ["-s", "-S"];
    for (int messageNumber = 1; messageNumber <= messageCount; messageNumber++)
    {
        if (messageNumber > 1)
        {
            arguments.Add("--next");
        }

        arguments.AddRange(["-u", $"{owner}:{password}", "-X", $"DELE {messageNumber}", pop3Url]);
    }

    return arguments;
}

bool IsADeleteStillUncommitted(Dictionary<string, int> counts)
{
    return emptiedOwners.Any(owner => counts[owner] > 0);
}

async Task PrintAnnsInboxOverImapAsync()
{
    CallToolResult search = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-u", "ann@example.com:annpass", imapUrl + "INBOX?ALL" },
    });
    using JsonDocument found = JsonDocument.Parse(search.Content.OfType<TextContentBlock>().Single().Text);
    string searchResult = found.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"IMAP SEARCH ALL for ann: {searchResult}");
}

// list_mailboxes for each owner: the message count of its INBOX.
async Task<Dictionary<string, int>> MessageCountsAsync()
{
    var counts = new Dictionary<string, int>();
    foreach (string owner in passwords.Keys)
    {
        CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["owner"] = owner,
        });
        JsonElement inbox = listed.StructuredContent!.Value.GetProperty("mailboxes")[0];
        counts[owner] = inbox.GetProperty("message_count").GetInt32();
    }

    return counts;
}

void PrintCounts(string moment, Dictionary<string, int> counts)
{
    foreach ((string owner, int count) in counts)
    {
        Console.WriteLine($"{moment}: {owner} message_count {count}");
    }
}
