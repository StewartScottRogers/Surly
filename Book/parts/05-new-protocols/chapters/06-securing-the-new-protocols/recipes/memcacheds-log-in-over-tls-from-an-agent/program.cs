// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a Memcached server with TLS and one account using surl-mcp, and logs in to it with curl-mcp, over
// the official MCP SDK. Run: dotnet run program.cs -- <login> [untrusted] [no-certificate]
//   alice:s3cret    the right password
//   alice:wrong     a wrong one
//   none            no login
//   untrusted       leave the certificate untrusted
//   no-certificate  start the server without one
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string login = args[0];
bool isCertificateTrusted = !args.Contains("untrusted");
bool hasCertificate = !args.Contains("no-certificate");

// Both hosts are confined to this folder, which holds server.pem and server.key.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One account, and TLS from the first byte.
string[] certificateArguments = hasCertificate ? ["--cert", "server.pem", "--key", "server.key"] : [];
string[] serverArguments = ["--user", "alice:s3cret", .. certificateArguments];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "memcacheds://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startAnswer = started.StructuredContent!.Value;
if (started.IsError == true)
{
    Console.WriteLine($"start_server: exit_code {startAnswer.GetProperty("exit_code")} ({startAnswer.GetProperty("exit_code_name")})");
    return 1;
}

string cacheUrl = startAnswer.GetProperty("bound_urls")[0].GetString()!;
bool isStored = await RunCommandAsync("set/greeting", "-d", "hello");
if (!isStored)
{
    return 1;
}

bool isRead = await RunCommandAsync("get/greeting");
return isRead ? 0 : 1;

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

// The curl tool runs curl's own arguments: --cacert is the certificate to trust and -u the login.
async Task<bool> RunCommandAsync(string commandPath, params string[] dataArguments)
{
    string[] trustArguments = isCertificateTrusted ? ["--cacert", "server.pem"] : [];
    string[] loginArguments = login == "none" ? [] : ["-u", login];
    string[] curlArguments = ["-s", "-S", .. trustArguments, .. loginArguments, .. dataArguments, cacheUrl + commandPath];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string streamName = exitCode == 0 ? "standardOutput" : "standardError";
    string text = answer.RootElement.GetProperty(streamName).GetProperty("content").GetString()!;
    Console.WriteLine($"curl {commandPath}: exit {exitCode}, {text.TrimEnd()}");
    return exitCode == 0;
}
