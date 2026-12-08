// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks that an app cannot mail outside its domains: surl-mcp serves example.com and
// example.org, the app's sends go through curl-mcp's curl tool, and get_exchanges shows each refusal.
// Run: dotnet run foreign-mail.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Billing = "billing@example.com";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP on a free port, serving two domains.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--mail-domain", "example.com",
        "--mail-domain", "example.org",
        "--mailbox", "billing@example.com:billpass",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "sales@example.org:salespass",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;

// The app's send to an outside address; then what the server answered its RCPT TO, from the record.
Console.WriteLine($"carol@elsewhere.org: {await SendAsync(Billing, "carol@elsewhere.org", "invoice.eml")}");
List<RecipientReply> recipientReplies = await RecordedRecipientRepliesAsync();
RecipientReply latestReply = recipientReplies[^1];
Console.WriteLine($"recorded: {latestReply.RecipientLine} -> {latestReply.ReplyLine}");

Console.WriteLine($"sales@example.org: {await SendAsync(Billing, "sales@example.org", "invoice.eml")}");
Console.WriteLine($"ann@mail.example.com: {await SendAsync(Billing, "ann@mail.example.com", "invoice.eml")}");
Console.WriteLine($"ann@example.com.evil.org: {await SendAsync(Billing, "ann@example.com.evil.org", "invoice.eml")}");

// Letter case: accepted, and the delivery into ann's mailbox comes within ten seconds.
Console.WriteLine($"ANN@EXAMPLE.COM: {await SendAsync(Billing, "ANN@EXAMPLE.COM", "invoice.eml")}");
Console.WriteLine($"delivered: {await WaitForDeliveryToAnnAsync()}");

// Only the envelope's recipients are judged: not the sender, not the header fields.
Console.WriteLine($"from noreply@elsewhere.org: {await SendAsync("noreply@elsewhere.org", "ann@example.com", "invoice.eml")}");
Console.WriteLine($"Cc carol@elsewhere.org, sent to ann: {await SendAsync(Billing, "ann@example.com", "cc-outside.eml")}");

// Every recipient the server refused, from the whole record.
List<RecipientReply> allReplies = await RecordedRecipientRepliesAsync();
IEnumerable<string> refusedRecipients = allReplies
    .Where(reply => reply.ReplyLine.StartsWith("550 "))
    .Select(reply => reply.RecipientLine["RCPT TO:".Length..]);
Console.WriteLine($"refused: {string.Join(", ", refusedRecipients)}");
return 0;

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

// The app's send through the curl tool; then a bounded wait until surl has ended the exchange.
async Task<string> SendAsync(string sender, string recipient, string messageFile)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[]
        {
            "-s", "-S",
            "-w", "%{response_code}",
            "-u", "billing@example.com:billpass",
            "--mail-from", sender,
            "--mail-rcpt", recipient,
            "-T", messageFile,
            smtpUrl + "app.example.com",
        },
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    await WaitForTheExchangeToEndAsync();
    return DescribeOutcome(answer);
}

async Task WaitForTheExchangeToEndAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "smtp",
        ["after_sequence"] = lastSequence,
        ["timeout_ms"] = 10000,
    });
    lastSequence = waited.StructuredContent!.Value
        .GetProperty("event")
        .GetProperty("sequence")
        .GetInt64();
}

// curl's exit code and the response code -w wrote, then its error message if it gave one.
string DescribeOutcome(JsonElement answer)
{
    JsonElement exitCode = answer.GetProperty("exitCode");
    string responseCode = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string errorText = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string outcome = $"curl exit {exitCode}, {responseCode}";
    if (errorText.Length == 0)
    {
        return outcome;
    }

    return $"{outcome}, {errorText}";
}

async Task<string> WaitForDeliveryToAnnAsync()
{
    CallToolResult delivered = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = "ann@example.com",
        ["timeout_ms"] = 10000,
    });
    return delivered.StructuredContent!.Value
        .GetProperty("event")
        .GetProperty("name")
        .GetString()!;
}

// Each RCPT TO line any client sent, with the server's next line, across every SMTP exchange recorded.
async Task<List<RecipientReply>> RecordedRecipientRepliesAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
        ["max_exchanges"] = 100,
    });
    return recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(RecipientRepliesIn)
        .ToList();
}

IEnumerable<RecipientReply> RecipientRepliesIn(JsonElement exchange)
{
    string[] lines = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        .ToArray();

    for (int index = 0; index + 1 < lines.Length; index++)
    {
        if (lines[index].StartsWith("RCPT TO:"))
        {
            yield return new RecipientReply(lines[index], lines[index + 1]);
        }
    }
}

record RecipientReply(string RecipientLine, string ReplyLine);
