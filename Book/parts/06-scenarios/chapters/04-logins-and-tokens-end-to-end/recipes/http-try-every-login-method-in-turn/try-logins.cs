// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent finds out which login methods a server lets a client use: it starts the server through
// surl-mcp, reads what a request with no login is offered, tries Basic, Digest and Bearer in turn
// through curl-mcp, and reads back the logins the server judged.
// Run: dotnet run try-logins.cs [-- <server> [<password>]]
//   (no argument)  http://, surl's defaults, and app's right password
//   plaintext      http:// with --allow-plaintext-auth --auth digest,bearer
//   basic-only     https:// with --auth basic
//   <password>     log in as app with this password instead
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string serverKind = args.Length > 0 ? args[0] : "";
string password = args.Length > 1 ? args[1] : "s3cret";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server: one password account, app, and one Bearer token (the empty user name), plus the
// options this run is about.
var serverArguments = new List<string> { "--user", "app:s3cret", "--user", ":tok-7f3a9c" };
string scheme = "http";
switch (serverKind)
{
    case "plaintext":
        serverArguments.AddRange(["--allow-plaintext-auth", "--auth", "digest,bearer"]);
        break;
    case "basic-only":
        serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key", "--auth", "basic"]);
        scheme = "https";
        break;
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { $"{scheme}://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "quarterly report\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string reportUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "report.txt";
long lastEndedExchange = 0;

await PrintWhatNoLoginIsOfferedAsync();
await TryEachLoginMethodAsync();
await PrintRecordedLoginsAsync();
return 0;

// What a request with no login is offered: the schemes of its WWW-Authenticate headers.
async Task PrintWhatNoLoginIsOfferedAsync()
{
    string headers = await CurlAsync("-s", "-D", "-", "-o", "body.out", reportUrl);
    string[] headerLines = headers.Split('\n');
    string status = headerLines[0].Split(' ')[1];
    string[] offeredSchemes = headerLines
        .Where(line => line.StartsWith("WWW-Authenticate:", StringComparison.OrdinalIgnoreCase))
        .Select(line => line.Split(' ', 3)[1])
        .Distinct()
        .ToArray();
    Console.WriteLine($"no login: {status}, offered [{string.Join(", ", offeredSchemes)}]");
}

// Each method in turn, one curl call each: the status it got.
async Task TryEachLoginMethodAsync()
{
    var loginMethods = new (string Name, string[] LoginArguments)[]
    {
        ("basic", ["--basic", "-u", $"app:{password}"]),
        ("digest", ["--digest", "-u", $"app:{password}"]),
        ("bearer", ["--oauth2-bearer", "tok-7f3a9c"]),
    };
    var usableMethods = new List<string>();
    foreach ((string name, string[] loginArguments) in loginMethods)
    {
        string status = await CurlAsync([.. loginArguments, "-s", "-o", "body.out", "-w", "%{http_code}", reportUrl]);
        Console.WriteLine($"{name}: {status}");
        if (status == "200")
        {
            usableMethods.Add(name);
        }
    }

    Console.WriteLine($"usable: {string.Join(", ", usableMethods)}");
}

// What the server judged, read once every exchange has ended: logins checked, refused or accepted.
async Task PrintRecordedLoginsAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvents = recorded.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement judged in loginEvents.EnumerateArray())
    {
        string verdict = judged.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"recorded: {judged.GetProperty("mechanism")} {judged.GetProperty("account")} {verdict}");
    }
}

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

// curl-mcp's curl tool, trusting server.pem: its standard output. Then wait, at most 10 seconds,
// for the server to end the exchange, so the record is complete before anyone reads it.
async Task<string> CurlAsync(params string[] requestArguments)
{
    string[] curlArguments = ["--cacert", "server.pem", "--max-time", "10", .. requestArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement standardOutput = answer.RootElement.GetProperty("standardOutput");

    await WaitForTheExchangeToEndAsync();

    bool hasOutput = standardOutput.ValueKind == JsonValueKind.Object;
    return hasOutput ? standardOutput.GetProperty("content").GetString() ?? "" : "";
}

async Task WaitForTheExchangeToEndAsync()
{
    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["after_sequence"] = lastEndedExchange,
        ["timeout_ms"] = 10_000,
    });
    if (ended.StructuredContent!.Value.TryGetProperty("event", out JsonElement endedEvent))
    {
        lastEndedExchange = endedEvent.GetProperty("sequence").GetInt64();
    }
}
