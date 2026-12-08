// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent stands up an integration test's environment with one surl-mcp start_server call: SMTP and
// IMAP for mail, HTTP for files, MQTT for messages. curl-mcp's curl tool plays the app; surl-mcp's
// read tools check what landed in each store.
// Run: dotnet run test-environment.cs -- <case>
//   right        the app mails, uploads and publishes as it should (the default)
//   wrong-topic  the app publishes on invoices/7 instead of orders/7
//   strict       the server is started without --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, four listeners on free ports, one account the app uses on SMTP, HTTP and MQTT.
var serverArguments = new List<string>
{
    "--allow-uploads",
    "--mail-domain", "example.com",
    "--mailbox", "app@example.com:apppass;protocols=smtp,http,mqtt",
    "--mailbox", "ann@example.com:annpass",
    "--topic", "orders/#;retain",
};
bool shouldAllowPlaintextPasswords = scenario != "strict";
if (shouldAllowPlaintextPasswords)
{
    serverArguments.Insert(0, "--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "http://127.0.0.1:0", "mqtt://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string smtpUrl = boundUrls[0];
string httpUrl = boundUrls[2];
string mqttUrl = boundUrls[3];

await RunTheAppAsync();
await WaitForTheBrokerToEndTheConnectionAsync();

// The test: each store read back through surl-mcp, with no client.
string subject = await ReadTheSubjectOfAnnsMailAsync();
JsonElement file = await SurlAsync("read_file", new() { ["path"] = "/invoice-7.txt" });
JsonElement retained = await SurlAsync("read_retained_message", new() { ["topic"] = "orders/7" });
Console.WriteLine($"read_retained_message: {retained.GetRawText()}");

var checks = new (string Store, string Actual, string Expected)[]
{
    ("mail", subject, "Order 7 shipped"),
    ("file", TextOrNone(file).TrimEnd(), "Invoice 7: 3 widgets, 42.00"),
    ("message", TextOrNone(retained), "shipped"),
};
foreach ((string store, string actual, string expected) in checks)
{
    bool isAsExpected = actual == expected;
    Console.WriteLine(isAsExpected ? $"{store}: {actual}" : $"FAIL: {store} is {actual}, want {expected}");
}

bool didEveryCheckPass = checks.All(check => check.Actual == check.Expected);
return didEveryCheckPass ? 0 : 1;

// The app: a mail to ann, the invoice uploaded, an event published.
async Task RunTheAppAsync()
{
    int mailExitCode = await CurlAsync(
        "--crlf", "-u", "app@example.com:apppass",
        "--mail-from", "app@example.com", "--mail-rcpt", "ann@example.com",
        "-T", "shipped.eml", smtpUrl + "example.com");
    Console.WriteLine($"app mailed ann: curl exit {mailExitCode}");

    int uploadExitCode = await CurlAsync("--digest", "-u", "app@example.com:apppass", "-T", "invoice-7.txt", httpUrl + "invoice-7.txt");
    Console.WriteLine($"app uploaded the invoice: curl exit {uploadExitCode}");

    string topic = scenario == "wrong-topic" ? "invoices/7" : "orders/7";
    int publishExitCode = await CurlAsync("-u", "app@example.com:apppass", "-d", "shipped", mqttUrl + topic);
    Console.WriteLine($"app published on {topic}: curl exit {publishExitCode}");
}

// A QoS 0 publish is not acknowledged, so curl can return before the broker keeps it. The broker's
// record of the MQTT connection ending comes after what it sent is applied, refused or not: wait for it.
async Task WaitForTheBrokerToEndTheConnectionAsync()
{
    JsonElement waitAnswer = await SurlAsync("wait_for_event", new()
    {
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "mqtt",
        ["timeout_ms"] = 10000,
    });
    JsonElement endedEvent = waitAnswer.TryGetProperty("event", out JsonElement wrappedEvent) ? wrappedEvent : waitAnswer;
    bool didTheConnectionEnd = endedEvent.TryGetProperty("sequence", out _);
    if (!didTheConnectionEnd)
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }
}

async Task<string> ReadTheSubjectOfAnnsMailAsync()
{
    JsonElement listed = await SurlAsync("list_messages", new() { ["owner"] = "ann@example.com", ["mailbox"] = "INBOX" });
    JsonElement messages = listed.GetProperty("messages");
    if (messages.GetArrayLength() == 0)
    {
        return "(none)";
    }

    JsonElement mail = await SurlAsync("read_message", new()
    {
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = messages[0].GetProperty("uid").GetInt64(),
    });
    string subjectLine = mail.GetProperty("text").GetString()!
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
    return subjectLine["Subject: ".Length..];
}

static string TextOrNone(JsonElement readAnswer)
{
    bool hasText = readAnswer.TryGetProperty("text", out JsonElement text);
    return hasText ? text.GetString()! : "(none)";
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

// A surl-mcp tool on this server, answering in structured content.
async Task<JsonElement> SurlAsync(string toolName, Dictionary<string, object?> toolArguments)
{
    toolArguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(toolName, toolArguments);
    return result.StructuredContent!.Value;
}

// The curl tool runs curl's own arguments; its exit code is what the app would see. -s keeps the meter out.
async Task<int> CurlAsync(params string[] curlArguments)
{
    string[] quietArguments = curlArguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.GetProperty("exitCode").GetInt32();
}
