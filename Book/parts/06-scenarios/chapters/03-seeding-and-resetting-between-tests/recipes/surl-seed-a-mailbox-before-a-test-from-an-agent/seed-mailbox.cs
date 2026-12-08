// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds ten messages into a mailbox with surl-mcp before the client connects, lets the
// client (curl-mcp's curl tool) read one over IMAP and delete one over POP3, and checks the result.
// Run: dotnet run seed-mailbox.cs -- [<address>]
//   (no argument)  seed ann@example.com and run the client (the default)
//   <address>      seed another address instead, such as bob@example.com
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string recipient = args.Length > 0 ? args[0] : "ann@example.com";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server: SMTP, IMAP and POP3 over one mail store, with one mailbox.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "pop3://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "ann@example.com:secret" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string imapUrl = boundUrls[1];
string pop3Url = boundUrls[2];

bool wasEveryMessageSeeded = await SeedTenMessagesAsync();
if (!wasEveryMessageSeeded)
{
    return 1;
}

JsonElement inbox = await InboxAsync();
Console.WriteLine($"seeded: {inbox.GetProperty("message_count")} messages, {inbox.GetProperty("unseen_count")} unseen");

// The client under test: it reads UID 3 over IMAP, then deletes message 1 over POP3.
string message = await CurlAsync(["-sS", "-u", "ann@example.com:secret", imapUrl + "INBOX;UID=3"]);
string subjectLine = message.Split('\n').First(line => line.StartsWith("Subject:")).TrimEnd();
Console.WriteLine($"the client read: {subjectLine}");
await CurlAsync(["-sS", "-u", "ann@example.com:secret", "-X", "DELE 1", pop3Url]);
Console.WriteLine("the client sent DELE 1");

int messagesBeforeTheDelete = inbox.GetProperty("message_count").GetInt32();
inbox = await WaitForTheCountToDropAsync(messagesBeforeTheDelete);
Console.WriteLine($"after: {inbox.GetProperty("message_count")} messages, {inbox.GetProperty("unseen_count")} unseen");
await ReportSeenAndLeftMessagesAsync();
return 0;

// The seed: ten messages, delivered as SMTP would deliver them, before any client connects.
async Task<bool> SeedTenMessagesAsync()
{
    for (int orderNumber = 1; orderNumber <= 10; orderNumber++)
    {
        CallToolResult seeded = await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["to"] = recipient,
            ["message"] = $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order {orderNumber:00}\r\n\r\nOrder {orderNumber:00} is ready.\r\n",
        });
        if (seeded.IsError == true)
        {
            Console.WriteLine(seeded.Content.OfType<TextContentBlock>().Single().Text);
            Console.WriteLine("tool error: yes");
            return false;
        }
    }

    return true;
}

// After: the store as the client left it, read from the server's side. The server commits the DELE
// as the POP3 session ends, so the agent reads again until the count drops, for at most 10 s.
async Task<JsonElement> WaitForTheCountToDropAsync(int messagesBefore)
{
    JsonElement currentInbox = await InboxAsync();
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (currentInbox.GetProperty("message_count").GetInt32() >= messagesBefore && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        currentInbox = await InboxAsync();
    }

    return currentInbox;
}

async Task ReportSeenAndLeftMessagesAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
    });
    JsonElement[] messagesLeft = listed.StructuredContent!.Value.GetProperty("messages").EnumerateArray().ToArray();
    IEnumerable<JsonElement> seenUids = messagesLeft
        .Where(IsSeen)
        .Select(summary => summary.GetProperty("uid"));
    IEnumerable<JsonElement> leftUids = messagesLeft.Select(summary => summary.GetProperty("uid"));
    Console.WriteLine($"seen: UID {string.Join(" ", seenUids)}");
    Console.WriteLine($"left: UID {string.Join(" ", leftUids)}");
}

static bool IsSeen(JsonElement summary)
{
    return summary
        .GetProperty("flags")
        .EnumerateArray()
        .Any(flag => flag.GetString() == @"\Seen");
}

// ann's INBOX, as list_mailboxes answers it.
async Task<JsonElement> InboxAsync()
{
    CallToolResult boxes = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
    });
    return boxes.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX")
        .Clone();
}

// One curl command line; curl-mcp answers in text, as JSON.
async Task<string> CurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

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
