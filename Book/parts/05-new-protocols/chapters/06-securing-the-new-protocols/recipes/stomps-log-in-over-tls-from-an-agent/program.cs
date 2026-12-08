// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a STOMP broker with one account using surl-mcp, sends a message with curl-mcp's
// curl tool, and asks the broker what its queue holds.
// Run: dotnet run program.cs -- <scheme> <login> [plaintext] [untrusted] [anonymous]
//   stomps alice:s3cret   TLS and the right password
//   stomps alice:wrong    TLS and a wrong password
//   stomps none           TLS and no login; add anonymous to loosen the server
//   stomp alice:s3cret    no TLS, the right password; add plaintext to loosen the server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scheme = args[0];
string login = args[1];
bool allowsPlaintextLogin = args.Contains("plaintext");
bool isCertificateUntrusted = args.Contains("untrusted");
bool allowsAnonymous = args.Contains("anonymous");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem and server.key, which openssl wrote.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one account; --allow-plaintext-auth and --allow-anonymous only when asked for.
var serverArguments = new List<string> { "--user", "alice:s3cret", "--queue", "jobs" };
if (scheme == "stomps")
{
    serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
}

if (allowsPlaintextLogin)
{
    serverArguments.Add("--allow-plaintext-auth");
}

if (allowsAnonymous)
{
    serverArguments.Add("--allow-anonymous");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { $"{scheme}://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp's curl tool takes curl's arguments, one list item each: -u is the login, --cacert the
// certificate to trust, -d the message. -sS hides the progress meter and keeps the error text.
var curlArguments = new List<string> { "-sS" };
if (!isCertificateUntrusted)
{
    curlArguments.AddRange(["--cacert", "server.pem"]);
}

if (login != "none")
{
    curlArguments.AddRange(["-u", login]);
}

curlArguments.AddRange(["-d", "hello", brokerUrl + "queue/jobs"]);
CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(sent.Content.OfType<TextContentBlock>().Single().Text).RootElement;
int curlExitCode = answer.GetProperty("exitCode").GetInt32();
Console.WriteLine($"curl exit {curlExitCode}");
Console.WriteLine($"err: {StreamText(answer.GetProperty("standardError"))}");

// surl-mcp: what the queue holds. A send is not acknowledged, so after one that went through, wait
// for the end of the client's exchange, which the broker records after applying it.
bool wasSent = curlExitCode == 0;
if (wasSent)
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
}

CallToolResult held = await surl.CallToolAsync("browse_queue", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["queue"] = "jobs",
});
JsonElement queuePage = held.StructuredContent!.Value;
IEnumerable<string?> messageTexts = queuePage.GetProperty("messages")
    .EnumerateArray()
    .Select(message => message.GetProperty("text").GetString());
int readyCount = queuePage.GetProperty("ready_count").GetInt32();
Console.WriteLine($"queue jobs holds {readyCount}: {string.Join(", ", messageTexts)}");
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

// A stream is null or an object with content, which may be empty.
static string StreamText(JsonElement stream)
{
    if (stream.ValueKind is JsonValueKind.Null)
    {
        return "";
    }

    return stream.GetProperty("content").GetString()!.Trim();
}
