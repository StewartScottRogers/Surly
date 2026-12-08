// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a Socket.IO server with one account using surl-mcp and emits an event with
// curl-mcp's curl tool.
// Run: dotnet run program.cs -- <scheme> <login> [plaintext] [untrusted] [token] [anonymous]
//   socketios alice:s3cret   TLS and the right password
//   socketios alice:wrong    TLS and a wrong password
//   socketios none           TLS and no login
//   socketios tok123:        a token account, started with the token option; :tok123 too
//   socketios bearer:tok123  the token itself, sent with --oauth2-bearer
//   socketios none           add anonymous to loosen the server for a client with no login
//   socketio alice:s3cret    no TLS, the right password; add plaintext to loosen the server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scheme = args[0];
string login = args[1];
bool allowsPlaintextLogin = args.Contains("plaintext");
bool isCertificateUntrusted = args.Contains("untrusted");
bool hasTokenAccount = args.Contains("token");
bool allowsAnonymous = args.Contains("anonymous");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem and server.key, which openssl wrote.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one account; the two loosening options only when asked for.
string account = hasTokenAccount ? ":tok123" : "alice:s3cret";
var serverArguments = new List<string> { "--user", account };
if (scheme == "socketios")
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
string namespaceUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp's curl tool takes curl's arguments, one list item each: -u is the login, --cacert the
// certificate to trust, -d the event to emit, -m 3 a bound on the call, which ends at the first event sent back. -sS hides the progress meter and keeps the error text.
var curlArguments = new List<string> { "-sS", "-m", "3" };
if (!isCertificateUntrusted)
{
    curlArguments.AddRange(["--cacert", "server.pem"]);
}

curlArguments.AddRange(LoginArguments(login));
curlArguments.AddRange(["-d", "[\"chat\",\"hi\"]", namespaceUrl]);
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

// bearer:<token> sends the token itself; none sends no login; anything else is a user name and password.
static string[] LoginArguments(string login)
{
    const string bearerPrefix = "bearer:";
    if (login.StartsWith(bearerPrefix))
    {
        return ["--oauth2-bearer", login[bearerPrefix.Length..]];
    }

    if (login == "none")
    {
        return [];
    }

    return ["-u", login];
}

// A stream is an object with content; a null one is read as empty.
static string StreamText(JsonElement stream)
{
    if (stream.ValueKind is JsonValueKind.Null)
    {
        return "";
    }

    return stream.GetProperty("content").GetString()!.Trim();
}
