// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an HTTPS server that takes TLS 1.3 only with surl-mcp, then runs curl against it
// twice with curl-mcp's curl tool: once as a TLS 1.2 client, once as a TLS 1.3 client.
// Run: dotnet run require-tls-13.cs -- <lowest>
//   1.3     the server takes TLS 1.3 only (the default)
//   1.2     the server keeps surl's default range, TLS 1.2 and 1.3
//   empty   the server is asked for nothing below 1.3 and nothing above 1.2
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string lowestVersion = args.Length > 0 ? args[0] : "1.3";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem and server.key, which openssl wrote.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = ServerArgumentsFor(lowestVersion),
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
if (started.IsError == true)
{
    string firstLine = TextOf(started).Split('\n')[0];
    Console.WriteLine($"start_server refused: {firstLine}");
    return 2;
}

string helloUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

// curl-mcp's curl tool takes curl's arguments, one list item each. --cacert trusts the certificate.
await FetchAsAsync(curl, "TLS 1.2 client", ["--tls-max", "1.2", "--cacert", "server.pem", "-s", helloUrl]);
await FetchAsAsync(curl, "TLS 1.3 client", ["--tlsv1.3", "--cacert", "server.pem", "-s", helloUrl]);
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

// surl-mcp: any option surl has goes in arguments, one list item each.
static List<string> ServerArgumentsFor(string lowestVersion)
{
    var arguments = new List<string> { "--cert", "server.pem", "--key", "server.key" };
    bool shouldRefuseBelowTls13 = lowestVersion != "1.2";
    if (shouldRefuseBelowTls13)
    {
        arguments.Add("--tlsv1.3");
    }

    bool shouldAskForAnEmptyRange = lowestVersion == "empty";
    if (shouldAskForAnEmptyRange)
    {
        arguments.AddRange(["--tls-max", "1.2"]);
    }

    return arguments;
}

static async Task FetchAsAsync(McpClient curl, string clientName, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = JsonDocument.Parse(TextOf(result)).RootElement;
    string exitCode = answer.GetProperty("exitCode").GetRawText();
    string body = TrimmedContentOf(answer.GetProperty("standardOutput"));
    Console.WriteLine($"{clientName}: exitCode {exitCode} {body}".TrimEnd());
}

static string TrimmedContentOf(JsonElement output)
{
    if (output.ValueKind == JsonValueKind.Null)
    {
        return "";
    }

    return output.GetProperty("content").GetString()!.Trim();
}

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
