// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an MQTT broker with one account using surl-mcp, logs in and publishes with
// curl-mcp's curl tool, and asks the broker what it kept.
// Run: dotnet run log-in.cs -- <scheme> <password>
//   mqtts s3cret   TLS and the right password (the default)
//   mqtts wrong    TLS and a wrong password
//   mqtts none     TLS and no user name
//   mqtt s3cret    no TLS, the right password
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scheme = args.Length > 0 ? args[0] : "mqtts";
string password = args.Length > 1 ? args[1] : "s3cret";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem and server.key, which openssl wrote.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { $"{scheme}://127.0.0.1:0" },
    ["arguments"] = ServerArgumentsFor(scheme),
});
JsonElement broker = started.StructuredContent!.Value;
string serverId = broker.GetProperty("server_id").GetString()!;
string baseUrl = broker.GetProperty("bound_urls")[0].GetString()!;

CallToolResult published = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = CurlArgumentsFor(password, baseUrl + "home/temp"),
});
JsonElement answer = JsonDocument.Parse(TextOf(published)).RootElement;
int exitCode = answer.GetProperty("exitCode").GetInt32();
string errorText = TrimmedContentOf(answer.GetProperty("standardError"));
Console.WriteLine($"curl exit {exitCode} {errorText}".TrimEnd());

// A QoS 0 publish is not acknowledged, so curl can return before the broker has kept it: after a
// publish that went through, ask again until the message is there, for at most 10 s.
bool wasPublished = exitCode == 0;
JsonElement kept = await ReadRetainedMessageAsync(surl, serverId);
DateTime deadline = DateTime.UtcNow.AddSeconds(10);
while (wasPublished && IsNothingRetained(kept) && DateTime.UtcNow < deadline)
{
    await Task.Delay(100);
    kept = await ReadRetainedMessageAsync(surl, serverId);
}

Console.WriteLine($"read_retained_message: {kept.GetRawText()}");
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

// One account and no loosening option; --topic keeps what is published under home.
static List<string> ServerArgumentsFor(string scheme)
{
    var arguments = new List<string> { "--user", "alice:s3cret", "--topic", "home/#;retain" };
    bool isTls = scheme == "mqtts";
    if (isTls)
    {
        arguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
    }

    return arguments;
}

// -u is the login, --cacert the certificate to trust, -d the message.
// -sS hides the progress meter and keeps the error text.
static List<string> CurlArgumentsFor(string password, string topicUrl)
{
    var arguments = new List<string> { "-sS", "--cacert", "server.pem" };
    bool shouldLogIn = password != "none";
    if (shouldLogIn)
    {
        arguments.AddRange(["-u", $"alice:{password}"]);
    }

    arguments.AddRange(["-d", "21.5", topicUrl]);
    return arguments;
}

static string TrimmedContentOf(JsonElement output)
{
    if (output.ValueKind == JsonValueKind.Null)
    {
        return "";
    }

    return output.GetProperty("content").GetString()!.Trim();
}

// The answer is {"retained":false} while the broker has kept nothing for the topic.
static bool IsNothingRetained(JsonElement kept) => kept.TryGetProperty("retained", out _);

static async Task<JsonElement> ReadRetainedMessageAsync(McpClient surl, string serverId)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = "home/temp",
    });
    return result.StructuredContent!.Value.Clone();
}

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
