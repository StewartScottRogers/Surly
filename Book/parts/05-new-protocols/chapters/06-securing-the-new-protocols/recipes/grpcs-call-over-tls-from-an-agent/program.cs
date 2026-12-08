// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a gRPC server over TLS with surl-mcp and calls it with curl-mcp's curl tool,
// trusting the certificate or not, with the right password or not.
// Run: dotnet run program.cs -- <case>
//   trusted          --cacert server.pem and the right password (the default)
//   untrusted        no --cacert
//   wrong-password   --cacert server.pem and a wrong password
//   in-clear         the same login to a plain grpc server
//   no-certificate   start a grpcs server with no --cert
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "trusted";

// Both hosts are confined to this folder, which holds server.pem and server.key.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: surl's TLS options go in arguments; the files are read from SURL_MCP_ROOT.
bool isInClear = scenario == "in-clear";
bool servesCertificate = scenario is not ("in-clear" or "no-certificate");

var serverArguments = new List<string> { "--user", "alice:s3cret" };
if (servesCertificate)
{
    serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
}

string listenUrl = isInClear ? "grpc://127.0.0.1:0" : "grpcs://127.0.0.1:0";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { listenUrl },
    ["arguments"] = serverArguments,
});
if (started.IsError == true)
{
    JsonElement refused = started.StructuredContent!.Value;
    Console.WriteLine($"exit_code: {refused.GetProperty("exit_code")} ({refused.GetProperty("exit_code_name")})");
    Console.WriteLine(TextOf(started));
    return 1;
}

string serverUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp: the curl tool runs curl with this command line; it answers in text, as JSON.
bool trustsCertificate = scenario is "trusted" or "wrong-password";
string login = scenario == "wrong-password" ? "alice:wrong" : "alice:s3cret";

var curlArguments = new List<string> { "-s", "-S" };
if (trustsCertificate)
{
    curlArguments.AddRange(["--cacert", "server.pem"]);
}

curlArguments.AddRange(["-u", login, "-d", "{\"message\":\"hello\"}", serverUrl + "surl.test.Echo/Echo"]);
CallToolResult called = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(TextOf(called)).RootElement;
Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());

string? standardError = answer.GetProperty("standardError").GetProperty("content").GetString();
if (!string.IsNullOrEmpty(standardError))
{
    // The first line is curl's own; what follows the code is the TLS library's or the server's words.
    string firstErrorLine = standardError.Split('\n')[0].TrimEnd('\r');
    Console.WriteLine(firstErrorLine);
}

bool isToolError = called.IsError == true;
string toolErrorShown = isToolError ? "yes" : "no";
Console.WriteLine($"tool error: {toolErrorShown}");
return isToolError ? 1 : 0;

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

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
