// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent resolves a test name over DNS over TLS: surl-mcp serves the zone over TLS and the service it
// names, and one call of curl-mcp's curl tool, with --dns-over-tls, looks the name up there and fetches
// the page.
// Run: dotnet run call-by-name.cs [-- case]
//   (no argument)          call api.example.test by name with curl's --dns-over-tls resolver
//   resolver-not-in-zone   the same call for old-api.example.test, a name the zone does not hold
//   resolver-untrusted     the same call without trusting the server's certificate
//   lookup                 ask for the answer with a dns:// URL, then call with --resolve
//   not-in-zone            ask for old-api.example.test
//   untrusted              ask without trusting the server's certificate
//   no-certificate         start the DNS over TLS listener with no certificate
//   self-signed            start it with --self-signed; call verifying, then with --insecure
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// DNS over TLS on one free port, with the certificate setup made unless the case says otherwise;
// the service on another.
string[] serverArguments = scenario switch
{
    "no-certificate" => ["--dns-transport", "tls"],
    "self-signed" => ["--self-signed", "--dns-transport", "tls"],
    _ => ["--cert", "server.pem", "--key", "server.key", "--dns-transport", "tls"],
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "dns://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["status.txt"] = "orders api: up\n" },
});
if (started.IsError == true)
{
    int startExitCode = started.StructuredContent!.Value.GetProperty("exit_code").GetInt32();
    string startMessage = started.Content.OfType<TextContentBlock>().First().Text;
    Console.WriteLine($"start refused: exit {startExitCode}");
    Console.WriteLine(startMessage.TrimEnd());
    return 1;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string dnsUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;
int httpPort = new Uri(httpUrl).Port;

const string Zone =
    "$ORIGIN example.test.\n" +
    "$TTL 300\n" +
    "@ IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300\n" +
    "@ IN NS ns1.example.test.\n" +
    "api IN A 127.0.0.1\n";

await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["apex"] = "example.test",
    ["zone_text"] = Zone,
});

bool isNameOutsideZone = scenario is "not-in-zone" or "resolver-not-in-zone";
string name = isNameOutsideZone ? "old-api.example.test" : "api.example.test";
string serviceUrl = $"http://{name}:{httpPort}/status.txt";
string resolverAddress = new Uri(dnsUrl).Authority;

bool shouldUseCurlResolver = scenario is "solution" or "resolver-not-in-zone" or "resolver-untrusted";
if (shouldUseCurlResolver)
{
    // One call: curl looks the name up on the DNS over TLS listener, then fetches the page.
    string[] trustArguments = scenario == "resolver-untrusted" ? [] : ["--cacert", "server.pem"];
    return await CallByNameAsync(trustArguments);
}

if (scenario == "self-signed")
{
    // No file holds the throwaway certificate, so the second call skips verification.
    await CallByNameAsync([]);
    return await CallByNameAsync(["--insecure"]);
}

return await LookUpThenCallAsync();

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

// One curl call by name, with --dns-over-tls as its resolver.
async Task<int> CallByNameAsync(string[] trustArguments)
{
    CurlRun call = await RunCurlAsync(["-s", "-S", "--max-time", "10", "--dns-over-tls", resolverAddress, .. trustArguments, serviceUrl]);
    Console.Write($"curl exit {call.ExitCode}\n{call.Output.TrimEnd()}\n");
    return call.ExitCode == 0 ? 0 : 1;
}

// Two calls: a dns:// lookup over TLS that answers as JSON, then the service called at that address.
async Task<int> LookUpThenCallAsync()
{
    string[] trustArguments = scenario == "untrusted" ? [] : ["--cacert", "server.pem"];
    CurlRun lookup = await RunCurlAsync(["-s", "-S", "--max-time", "10", "--dns-transport", "tls", .. trustArguments, "--dns-json", dnsUrl + name]);
    if (lookup.ExitCode != 0)
    {
        // The error text names the platform's TLS library; the exit code is the same everywhere.
        Console.WriteLine($"lookup: curl exit {lookup.ExitCode}");
        return 1;
    }

    using JsonDocument answer = JsonDocument.Parse(lookup.Output);
    string status = answer.RootElement.GetProperty("status").GetString()!;
    string? address = FirstAddressIn(answer.RootElement);
    Console.WriteLine($"{name}: {status}, {address ?? "no address"}");
    if (address is null)
    {
        return 1;
    }

    // The call: the URL keeps the name; --resolve connects that name and port to the address.
    CurlRun call = await RunCurlAsync("-s", "-S", "--max-time", "10", "--resolve", $"{name}:{httpPort}:{address}", serviceUrl);
    Console.Write($"call: curl exit {call.ExitCode}\n{call.Output}");
    return call.ExitCode == 0 ? 0 : 1;
}

// One curl tool call: its exit code, and its standard output, or its standard error when it failed.
async Task<CurlRun> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument reply = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = reply.RootElement.GetProperty("exitCode").GetInt32();
    bool hasSucceeded = exitCode == 0;
    string outputStream = hasSucceeded ? "standardOutput" : "standardError";
    string output = reply.RootElement
        .GetProperty(outputStream)
        .GetProperty("content")
        .GetString()!;
    return new CurlRun(exitCode, output);
}

static string? FirstAddressIn(JsonElement answer)
{
    return answer.GetProperty("answer")
        .EnumerateArray()
        .Where(record => record.GetProperty("type").GetString() == "A")
        .Select(record => record.GetProperty("data").GetProperty("address").GetString())
        .FirstOrDefault();
}

record CurlRun(int ExitCode, string Output);
