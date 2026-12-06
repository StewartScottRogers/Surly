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
bool plaintext = args.Contains("plaintext");
bool untrusted = args.Contains("untrusted");
bool token = args.Contains("token");
bool anonymous = args.Contains("anonymous");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem and server.key, which openssl wrote.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp", Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = here },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp", Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = here },
}));

// surl-mcp: one account; the two loosening options only when asked for.
var serverArguments = new List<string> { "--user", token ? ":tok123" : "alice:s3cret" };
if (scheme == "socketios") serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
if (plaintext) serverArguments.Add("--allow-plaintext-auth");
if (anonymous) serverArguments.Add("--allow-anonymous");
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { $"{scheme}://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
string url = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp's curl tool takes curl's arguments, one list item each: -u is the login, --cacert the
// certificate to trust, -d the event to emit, -m 3 a bound on the call, which ends at the first event sent back. -sS hides the progress meter and keeps the error text.
var curlArgs = new List<string> { "-sS", "-m", "3" };
if (!untrusted) curlArgs.AddRange(["--cacert", "server.pem"]);
if (login.StartsWith("bearer:")) curlArgs.AddRange(["--oauth2-bearer", login["bearer:".Length..]]);
else if (login != "none") curlArgs.AddRange(["-u", login]);
curlArgs.AddRange(["-d", "[\"chat\",\"hi\"]", url]);
CallToolResult called = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArgs });
JsonElement answer = JsonDocument.Parse(called.Content.OfType<TextContentBlock>().Single().Text).RootElement;
Console.WriteLine($"curl exit {answer.GetProperty("exitCode").GetInt32()}");
Console.WriteLine($"out: {Text(answer.GetProperty("standardOutput"))}");
Console.WriteLine($"err: {Text(answer.GetProperty("standardError"))}");
return 0;

// A stream is an object with content; a null one is read as empty.
static string Text(JsonElement stream) =>
    stream.ValueKind == JsonValueKind.Null ? "" : stream.GetProperty("content").GetString()!.Trim();
