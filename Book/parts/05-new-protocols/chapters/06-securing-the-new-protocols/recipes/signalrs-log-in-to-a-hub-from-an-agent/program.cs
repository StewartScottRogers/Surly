// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a SignalR hub with one account using surl-mcp and calls its Echo method with
// curl-mcp's curl tool.
// Run: dotnet run program.cs -- <scheme> <login> [plaintext] [anonymous] [untrusted]
//   signalrs alice:s3cret   TLS and the right password
//   signalrs alice:wrong    TLS and a wrong password
//   signalrs none           TLS and no login
//   signalr alice:s3cret    no TLS, the right password; add plaintext to loosen the server
//   signalrs none anonymous TLS and no login, to a server loosened to allow it
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scheme = args[0];
string login = args[1];
bool allowsPlaintextLogin = args.Contains("plaintext");
bool allowsAnonymous = args.Contains("anonymous");
bool isCertificateUntrusted = args.Contains("untrusted");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem and server.key, which openssl wrote.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one account; --allow-plaintext-auth and --allow-anonymous only when asked for.
var serverArguments = new List<string> { "--user", "alice:s3cret" };
if (scheme == "signalrs")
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
string hubUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp's curl tool takes curl's arguments, one list item each: -u is the login, --cacert the
// certificate to trust, -d the one message sent after the handshake. -sS hides the progress meter and keeps the error text.
var curlArguments = new List<string> { "-sS" };
if (!isCertificateUntrusted)
{
    curlArguments.AddRange(["--cacert", "server.pem"]);
}

if (login != "none")
{
    curlArguments.AddRange(["-u", login]);
}

curlArguments.AddRange(["-d", "{\"type\":1,\"target\":\"Echo\",\"arguments\":[\"hi\"]}", hubUrl]);
CallToolResult called = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(called.Content.OfType<TextContentBlock>().Single().Text).RootElement;
Console.WriteLine($"curl exit {answer.GetProperty("exitCode").GetInt32()}");
Console.WriteLine($"out: {StreamText(answer.GetProperty("standardOutput"))}");
Console.WriteLine($"err: {StreamText(answer.GetProperty("standardError"))}");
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

// A stream is null when empty, else an object with content.
static string StreamText(JsonElement stream)
{
    if (stream.ValueKind is JsonValueKind.Null)
    {
        return "";
    }

    return stream.GetProperty("content").GetString()!.Trim();
}
