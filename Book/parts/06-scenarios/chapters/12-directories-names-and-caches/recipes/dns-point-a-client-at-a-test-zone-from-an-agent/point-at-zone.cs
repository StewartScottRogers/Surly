// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent points a client at a test zone: surl-mcp serves the zone over DNS over HTTPS and the service
// the zone names, add_dns_zone seeds the zone, and curl-mcp's curl tool calls the service by name with
// its lookups sent to the test server.
// Run: dotnet run point-at-zone.cs [-- case]
//   (no argument)  seed the zone, then call api.example.test
//   before-seed    call api.example.test before the zone is seeded
//   not-in-zone    seed the zone, then call old-api.example.test
//   untrusted      seed the zone, then call without trusting the DNS server's certificate
//   read-back      seed the zone, then read it back
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "call";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

TestServer server = await StartDnsAndServiceAsync(surl);

bool shouldSeedZone = scenario != "before-seed";
if (shouldSeedZone)
{
    await SeedTestZoneAsync(surl, server.Id);
}

if (scenario == "read-back")
{
    Console.Write(await ReadZoneAsync(surl, server.Id));
    return 0;
}

// The client's call by name; --doh-url sends its lookups to the test server, --cacert trusts its certificate.
string serviceName = scenario == "not-in-zone" ? "old-api.example.test" : "api.example.test";
bool shouldTrustCertificate = scenario != "untrusted";
List<string> curlArguments = BuildCurlArguments(server, serviceName, shouldTrustCertificate);
CallToolResult called = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

string answerText = called.Content.OfType<TextContentBlock>().Single().Text;
using JsonDocument answer = JsonDocument.Parse(answerText);
int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
bool hasSucceeded = exitCode == 0;
Console.WriteLine($"curl exit {exitCode}, tool error {called.IsError == true}");

string streamToPrint = hasSucceeded ? "standardOutput" : "standardError";
Console.Write(answer.RootElement.GetProperty(streamToPrint).GetProperty("content").GetString());
return hasSucceeded ? 0 : 1;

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

// DNS over HTTPS on one free port, with the certificate setup made; the service on another.
static async Task<TestServer> StartDnsAndServiceAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "dns://127.0.0.1:0", "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--dns-transport", "https" },
        ["files"] = new Dictionary<string, string> { ["status.txt"] = "orders api: up\n" },
    });
    JsonElement startAnswer = started.StructuredContent!.Value;
    string serverId = startAnswer.GetProperty("server_id").GetString()!;
    JsonElement boundUrls = startAnswer.GetProperty("bound_urls");
    int dnsPort = new Uri(boundUrls[0].GetString()!).Port;
    int httpPort = new Uri(boundUrls[1].GetString()!).Port;
    return new TestServer(serverId, dnsPort, httpPort);
}

// The test zone: the orders service, api, at the loopback address.
static async Task SeedTestZoneAsync(McpClient surl, string serverId)
{
    await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["apex"] = "example.test",
        ["zone_text"] = "$ORIGIN example.test.\n$TTL 300\n@ IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300\n@ IN NS ns1.example.test.\napi IN A 127.0.0.1\n",
    });
}

static async Task<string?> ReadZoneAsync(McpClient surl, string serverId)
{
    CallToolResult zone = await surl.CallToolAsync("read_zone", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["apex"] = "example.test",
    });
    return zone.StructuredContent!.Value.GetProperty("zone").GetString();
}

static List<string> BuildCurlArguments(TestServer server, string serviceName, bool shouldTrustCertificate)
{
    var curlArguments = new List<string> { "-s", "-S", "--max-time", "10", "--doh-url", $"https://127.0.0.1:{server.DnsPort}/dns-query" };
    if (shouldTrustCertificate)
    {
        curlArguments.AddRange(["--cacert", "server.pem"]);
    }

    curlArguments.Add($"http://{serviceName}:{server.HttpPort}/status.txt");
    return curlArguments;
}

// The running surl-mcp server: the id that later calls name, the DNS over HTTPS port and the service's port.
record TestServer(string Id, int DnsPort, int HttpPort);
