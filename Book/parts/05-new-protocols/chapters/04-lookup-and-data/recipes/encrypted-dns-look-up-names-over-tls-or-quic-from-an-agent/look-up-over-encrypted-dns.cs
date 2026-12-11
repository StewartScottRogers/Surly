// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches by host name with every name looked up on an encrypted DNS server: surl-mcp serves
// the zone over DNS over TLS and DNS over QUIC, with no plain DNS, and the service beside it;
// curl-mcp's curl tool, with --dns-over-tls, looks the names up there and fetches the files.
// Run: dotnet run look-up-over-encrypted-dns.cs [-- case]
//   (no argument)          fetch api.example.test with --dns-over-tls and --cacert
//   every-name             fetch api.example.test and docs.example.test in one call
//   tls-untrusted          the same call without trusting the server's certificate
//   name-not-in-zone       the same call for old-api.example.test, a name the zone does not hold
//   separate-ports         report whether the two transports, given port 0, got ports of their own
//   quic-listener-answers  ask the DNS over QUIC listener for api.example.test with a dns:// URL
//   quic-ignores-cacert    fetch api.example.test with --dns-over-quic and --cacert
//   one-resolver           give --dns-over-tls and --dns-over-quic together
//   udp-and-quic-one-port  start plain UDP and QUIC on one port, the number given after the case
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The zone's two encrypted transports, with the certificate setup made, and the service. Port 0 gives
// each transport a free port of its own; a port number given after the case puts both on that one.
bool isUdpAndQuic = scenario == "udp-and-quic-one-port";
string dnsTransports = isUdpAndQuic ? "udp,quic" : "tls,quic";
string dnsPort = isUdpAndQuic ? args[1] : "0";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { $"dns://127.0.0.1:{dnsPort}", "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--dns-transport", dnsTransports },
    ["files"] = new Dictionary<string, string>
    {
        ["status.txt"] = "orders api: up\n",
        ["docs.txt"] = "orders docs: v2\n",
    },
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
// One bound URL per transport, DNS over TLS first, then DNS over QUIC, then the service.
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string dnsOverTlsUrl = boundUrls[0].GetString()!;
string dnsOverQuicUrl = boundUrls[1].GetString()!;
int httpPort = new Uri(boundUrls[2].GetString()!).Port;
string tlsResolver = new Uri(dnsOverTlsUrl).Authority;
string quicResolver = new Uri(dnsOverQuicUrl).Authority;

const string Zone =
    "$ORIGIN example.test.\n" +
    "$TTL 300\n" +
    "@ IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300\n" +
    "@ IN NS ns1.example.test.\n" +
    "api IN A 127.0.0.1\n" +
    "docs IN A 127.0.0.1\n";

await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["apex"] = "example.test",
    ["zone_text"] = Zone,
});

if (scenario == "separate-ports")
{
    bool areOnSeparatePorts = new Uri(dnsOverTlsUrl).Port != new Uri(dnsOverQuicUrl).Port;
    Console.WriteLine($"dns bound urls: {boundUrls.GetArrayLength() - 1}, separate ports: {areOnSeparatePorts}");
    return 0;
}

string statusUrl = $"http://api.example.test:{httpPort}/status.txt";
string[] commonArguments = ["-s", "-S", "--max-time", "10"];
string[] trustTestCertificate = ["--cacert", "server.pem"];

string[] curlArguments = scenario switch
{
    "every-name" =>
        [.. commonArguments, "--dns-over-tls", tlsResolver, .. trustTestCertificate,
         statusUrl, $"http://docs.example.test:{httpPort}/docs.txt"],
    "tls-untrusted" =>
        [.. commonArguments, "--dns-over-tls", tlsResolver, statusUrl],
    "name-not-in-zone" =>
        [.. commonArguments, "--dns-over-tls", tlsResolver, .. trustTestCertificate,
         $"http://old-api.example.test:{httpPort}/status.txt"],
    "quic-listener-answers" =>
        [.. commonArguments, "--dns-transport", "quic", .. trustTestCertificate, "--dns-json",
         dnsOverQuicUrl + "api.example.test"],
    "quic-ignores-cacert" =>
        [.. commonArguments, "--dns-over-quic", quicResolver, .. trustTestCertificate, statusUrl],
    "one-resolver" =>
        [.. commonArguments, "--dns-over-tls", tlsResolver, "--dns-over-quic", quicResolver,
         .. trustTestCertificate, statusUrl],
    _ =>
        [.. commonArguments, "--dns-over-tls", tlsResolver, .. trustTestCertificate, statusUrl],
};

CurlRun run = await RunCurlAsync(curlArguments);
Console.WriteLine($"curl exit {run.ExitCode}");
if (scenario == "quic-listener-answers" && run.ExitCode == 0)
{
    using JsonDocument answer = JsonDocument.Parse(run.Output);
    string status = answer.RootElement.GetProperty("status").GetString()!;
    Console.WriteLine($"api.example.test: {status}, {FirstAddressIn(answer.RootElement) ?? "no address"}");
}
else
{
    Console.WriteLine(run.Output.TrimEnd());
}
return run.ExitCode == 0 ? 0 : 1;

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

// One curl tool call: its exit code, and its standard output, or its standard error when it failed.
async Task<CurlRun> RunCurlAsync(string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = arguments,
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
