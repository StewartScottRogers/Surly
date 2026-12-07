// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent scans a POP3 maildrop with UIDL and TOP through curl-mcp, chooses the message it wants
// by its Subject, and retrieves only that one in full.
// Run: dotnet run scan-maildrop.cs [-- <case>]
//   (no argument)  scan three messages, retrieve the delayed order
//   after-delete   delete message 1 first, then find the delayed order again by its unique ID
//   lines          TOP 2 2
//   whole          TOP 2 99 against the whole message
//   one-id         UIDL 2, read with -v
//   same-session   DELE 1 then UIDL in one session
//   missing        TOP for a message that is not there
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Owner = "ann@example.com";
const string OwnerCredentials = "ann@example.com:annpass";
string caseName = args.Length > 0 ? args[0] : "scan";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartPop3ServerAsync(surl);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string pop3Url = startedServer.GetProperty("bound_urls")[0].GetString()!;

bool hasThirdArrived = await SeedOrdersAsync();
if (!hasThirdArrived)
{
    Console.WriteLine("the third message never arrived");
    return 1;
}

switch (caseName)
{
    case "missing":
        await ReportMissingMessageAsync();
        return 1;
    case "lines":
        await ShowFirstTwoBodyLinesAsync();
        return 0;
    case "whole":
        await CompareTopWithRetrieveAsync();
        return 0;
    case "one-id":
        await ShowSingleUniqueIdAsync();
        return 0;
    case "same-session":
        await ListInSessionThatDeletedAsync();
        return 0;
    case "after-delete":
        // DELE takes effect when the session ends; the next session numbers the messages again.
        await RunCurlAsync("-u", OwnerCredentials, "-X", "DELE 1", pop3Url);
        Console.WriteLine("deleted message 1");
        break;
}

string delayedMessageNumber = await FindDelayedOrderByHeadersAsync();

// Only the chosen message is retrieved in full: a POP3 URL ending in its number is RETR.
string fullMessage = await ReadCurlOutputAsync("-u", OwnerCredentials, pop3Url + delayedMessageNumber);
string firstBodyLine = fullMessage.Split("\r\n\r\n")[1].Split("\r\n")[0];
Console.WriteLine($"retrieved {delayedMessageNumber}: {firstBodyLine}");
return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// POP3 on a free port, example.com, one mailbox.
static async Task<JsonElement> StartPop3ServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "pop3://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", OwnerCredentials },
    });
    return started.StructuredContent!.Value;
}

// Three orders, then a bounded wait for the delivery event of the third.
async Task<bool> SeedOrdersAsync()
{
    string[] subjects = ["Order 1 shipped", "Order 2 delayed", "Order 3 shipped"];
    foreach (string subject in subjects)
    {
        await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["to"] = Owner,
            ["message"] = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: {subject}\r\n\r\nFirst line.\r\nSecond line.\r\n",
        });
    }

    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = $"{Owner}/INBOX/;UID=3",
        ["timeout_ms"] = 10_000,
    });
    return waited.StructuredContent!.Value.TryGetProperty("event", out _);
}

// The scan: UIDL for the numbers and unique IDs, then TOP n 0 for each header.
async Task<string> FindDelayedOrderByHeadersAsync()
{
    string uniqueIdListing = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "UIDL", pop3Url);
    string[] uniqueIdLines = uniqueIdListing.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    string wantedNumber = "";
    foreach (string uniqueIdLine in uniqueIdLines)
    {
        string messageNumber = uniqueIdLine.Split(' ')[0];
        string header = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", $"TOP {messageNumber} 0", pop3Url);
        string subjectLine = header.Split("\r\n").Single(line => line.StartsWith("Subject: "));
        Console.WriteLine($"{uniqueIdLine}: {subjectLine}");
        if (subjectLine.EndsWith("delayed"))
        {
            wantedNumber = messageNumber;
        }
    }

    return wantedNumber;
}

async Task ReportMissingMessageAsync()
{
    JsonElement failed = await RunCurlAsync("-u", OwnerCredentials, "-X", "TOP 9 0", pop3Url);
    string standardError = failed.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"TOP 9 0: curl exit {failed.GetProperty("exitCode")}: {standardError}");
}

// TOP 2 2: the header, the blank line, and the first two lines of the body.
async Task ShowFirstTwoBodyLinesAsync()
{
    string topAnswer = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "TOP 2 2", pop3Url);
    string bodyLines = topAnswer.Split("\r\n\r\n")[1];
    Console.Write($"TOP 2 2 body:\n{bodyLines.Replace("\r\n", "\n")}");
}

// More lines than the body has: TOP answers the whole message, the same bytes as retrieving it.
async Task CompareTopWithRetrieveAsync()
{
    string topAnswer = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "TOP 2 99", pop3Url);
    string wholeMessage = await ReadCurlOutputAsync("-u", OwnerCredentials, pop3Url + "2");
    bool isSameMessage = topAnswer == wholeMessage;
    Console.WriteLine($"TOP 2 99: {topAnswer.Length} characters; retrieved 2: {wholeMessage.Length}; same: {isSameMessage}");
}

// UIDL with a number answers on its status line, which curl does not print; -v shows it.
async Task ShowSingleUniqueIdAsync()
{
    JsonElement answer = await RunCurlAsync("-v", "-u", OwnerCredentials, "-X", "UIDL 2", pop3Url);
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    string statusLine = standardError
        .Split('\n')
        .Select(line => line.Trim())
        .First(line => line.StartsWith("< +OK 2 "));
    Console.WriteLine($"UIDL 2: standard output {StandardOutput(answer).Length} characters; -v {statusLine}");
}

// --next keeps one session: after DELE 1, UIDL still lists 2 and 3 under their old numbers.
async Task ListInSessionThatDeletedAsync()
{
    string listing = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "DELE 1", pop3Url, "--next", "-u", OwnerCredentials, "-X", "UIDL", pop3Url);
    Console.Write($"same session:\n{listing.Replace("\r\n", "\n")}");
}

async Task<string> ReadCurlOutputAsync(params string[] curlArguments)
{
    JsonElement answer = await RunCurlAsync(curlArguments);
    return StandardOutput(answer);
}

// Untrimmed: the message lengths compared above include the last line's ending.
static string StandardOutput(JsonElement curlAnswer) =>
    curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!;

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
