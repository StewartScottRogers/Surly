// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a gRPC server that requires a client certificate (surl-mcp), calls it with curl-mcp's curl tool, and
// reads from the server whether a gRPC call was ever begun. Run: dotnet run program.cs -- <server> <caller>
//   server  certificate-only (a certificate is enough), no-way-in (a certificate, no account and no anonymous calls),
//           unchecked (no certificate asked for)
//   caller  billing (the authority's certificate), stranger (another authority's), none
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string serverKind = args[0];
string callerName = args[1];

// Both hosts are confined to this folder, which holds the certificates openssl made.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "grpcs://127.0.0.1:0" },
    ["arguments"] = ServerArguments(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string echoUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "surl.test.Echo/Echo";

string[] curlArguments =
[
    "-sS", "--max-time", "20", "--cacert", "server.pem", .. CallerCertificate(), "-d", "{\"message\":\"hello\"}", echoUrl,
];
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
JsonElement answer = JsonDocument.Parse(answerText).RootElement;
int exitCode = answer.GetProperty("exitCode").GetInt32();
if (exitCode == 0)
{
    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
    return 0;
}

// 22 is a call the server answered with a gRPC status. Any other code is the TLS library's, and differs by platform.
bool isCallRefused = exitCode == 22;
Console.WriteLine(isCallRefused ? "refused with a gRPC status" : "refused in the handshake");
Console.WriteLine($"bytes the server received after the handshake: {await ReceivedByteCountAsync()}");
return 1;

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

// --cacert names the authority a caller's certificate must come from. It is what makes the server ask for one.
List<string> ServerArguments()
{
    var arguments = new List<string> { "--cert", "server.pem", "--key", "server.key" };
    if (serverKind != "unchecked")
    {
        arguments.AddRange(["--cacert", "ca.pem"]);
    }

    if (serverKind != "no-way-in")
    {
        arguments.Add("--allow-anonymous");
    }

    return arguments;
}

string[] CallerCertificate()
{
    return callerName switch
    {
        "billing" => ["--cert", "client.p12:s3cret", "--cert-type", "P12"],
        "stranger" => ["--cert", "stranger.p12:s3cret", "--cert-type", "P12"],
        _ => [],
    };
}

// The server ends the exchange a moment after the caller has gone, so the agent waits for that event.
async Task<string> ReceivedByteCountAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    long receivedByteCount = waited.StructuredContent!.Value
        .GetProperty("event")
        .GetProperty("received_byte_count")
        .GetInt64();
    return receivedByteCount == 0 ? "0" : "more than 0";
}
