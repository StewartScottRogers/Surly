// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an HTTPS server that requires a client certificate (surl-mcp) and fetches from it
// with curl-mcp's curl tool, presenting a certificate or not.
// Run: dotnet run program.cs -- <authority> <client>
//   authority  ca.pem (the test authority), none (ask for no certificate), or another file
//   client     p12 (client.p12), pem (client.pem and client.key), stranger (stranger.p12), or none
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string authority = args[0];
string presentedCertificate = args[1];

// Both hosts are confined to this folder, which holds the certificates openssl made.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = ServerArgumentsFor(authority),
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement server = started.StructuredContent!.Value;
if (started.IsError == true)
{
    return ReportRefusedStart(server);
}

string serverId = server.GetProperty("server_id").GetString()!;
string helloUrl = server.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

// curl-mcp's curl tool, since transfer has no field for a client certificate.
List<string> curlArguments = CurlArgumentsFor(presentedCertificate, helloUrl);
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(TextOf(fetched)).RootElement;
int exitCode = answer.GetProperty("exitCode").GetInt32();
if (exitCode == 0)
{
    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
    return 0;
}

string toolErrorState = fetched.IsError == true ? "tool error" : "no error";
Console.WriteLine($"curl failed: {toolErrorState}, exitCode {exitCode}");
Console.Write(answer.GetProperty("standardError").GetProperty("content").GetString());

await ReportEndedExchangeAsync(surl, serverId);
return 1;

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

// The server's certificate and key, and --cacert, the authority a client certificate must come from.
static List<string> ServerArgumentsFor(string authority)
{
    var arguments = new List<string> { "--cert", "server.pem", "--key", "server.key" };
    bool shouldAskForClientCertificate = authority != "none";
    if (shouldAskForClientCertificate)
    {
        arguments.AddRange(["--cacert", authority]);
    }

    return arguments;
}

static int ReportRefusedStart(JsonElement refusal)
{
    JsonElement exitCode = refusal.GetProperty("exit_code");
    Console.WriteLine($"exit_code: {exitCode} ({refusal.GetProperty("exit_code_name")})");
    Console.WriteLine(refusal.GetProperty("lines")[0].GetString());
    return exitCode.GetInt32();
}

static List<string> CurlArgumentsFor(string presentedCertificate, string url)
{
    var arguments = new List<string> { "-sS", "--max-time", "10", "--cacert", "server.pem" };
    string[] certificateArguments = presentedCertificate switch
    {
        "p12" => ["--cert", "client.p12:s3cret", "--cert-type", "P12"],
        "stranger" => ["--cert", "stranger.p12:s3cret", "--cert-type", "P12"],
        "pem" => ["--cert", "client.pem", "--key", "client.key"],
        _ => [],
    };
    arguments.AddRange(certificateArguments);
    arguments.Add(url);
    return arguments;
}

// A refused handshake ends with no request read.
static async Task ReportEndedExchangeAsync(McpClient surl, string serverId)
{
    CallToolResult events = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 5000,
    });
    JsonElement ended = events.StructuredContent!.Value.GetProperty("event");
    Console.WriteLine($"server: exchange {ended.GetProperty("exchange_id")} ended, {ended.GetProperty("received_byte_count")} bytes received");
}

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
