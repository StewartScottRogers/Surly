// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches from a DANE-checked host: surl-mcp starts an HTTPS server and a DNS server that
// holds the host's TLSA record, and curl-mcp's curl tool fetches with --dane naming that DNS server.
// Run: dotnet run program.cs -- <case>
//   dane            --cacert and --dane (the default)
//   without-dane    --cacert only
//   insecure        -k and --dane
//   no-resolver     --dane naming the HTTPS port, where nothing answers DNS
//   by-address      --dane, the server reached by its address, the resolver not there
//   record          ask the DNS server for the TLSA record itself
//   tlsa-by-name    the same, from a zone that writes the record as TLSA, not TYPE52
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "dane";

// Both hosts are confined to this folder, which holds the certificate openssl made.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult httpsStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
int httpsPort = new Uri(BoundUrlOf(httpsStarted)).Port;

CallToolResult dnsStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "dns://127.0.0.1:0" },
});
JsonElement dnsServer = dnsStarted.StructuredContent!.Value;
string dnsUrl = BoundUrlOf(dnsStarted);
int dnsPort = new Uri(dnsUrl).Port;

CallToolResult zoneAdded = await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
{
    ["server_id"] = dnsServer.GetProperty("server_id").GetString(),
    ["apex"] = "example.test",
    ["zone_text"] = ZoneText(scenario == "tlsa-by-name"),
});
if (zoneAdded.IsError == true)
{
    Console.WriteLine($"add_dns_zone failed: {TextOf(zoneAdded)}");
    return 1;
}

List<string> curlArguments = CurlArgumentsFor(scenario, httpsPort, dnsPort, dnsUrl);
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(TextOf(fetched)).RootElement;
int exitCode = answer.GetProperty("exitCode").GetInt32();
if (exitCode == 0)
{
    Console.Write(ContentOf(answer, "standardOutput"));
    return 0;
}

// A refusal is a tool error; the agent reports curl's exit code and the first line of its message,
// which says why. The lines after it are curl's general advice about certificates.
string toolErrorState = fetched.IsError == true ? "tool error" : "no error";
string reason = ContentOf(answer, "standardError").Split('\n')[0].TrimEnd();
Console.WriteLine($"curl refused: {toolErrorState}, exitCode {exitCode}");
Console.WriteLine(reason);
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

// The TLSA record for _<port>._tcp.www.example.test: usage 3, selector 1, matching type 1, a digest
// of zeros. The wildcard owner answers for whatever port the HTTPS server was given.
static string ZoneText(bool shouldWriteTlsaByName)
{
    string tlsaRecord = shouldWriteTlsaByName
        ? "*._tcp.www IN TLSA 3 1 1 0000000000000000000000000000000000000000000000000000000000000000"
        : @"*._tcp.www IN TYPE52 \# 35 0301010000000000000000000000000000000000000000000000000000000000000000";
    return $"""
        $ORIGIN example.test.
        $TTL 3600
        @    IN SOA ns1.example.test. admin.example.test. 1 7200 3600 1209600 300
        @    IN NS  ns1.example.test.
        ns1  IN A   127.0.0.1
        www  IN A   127.0.0.1
        {tlsaRecord}
        """;
}

static List<string> CurlArgumentsFor(string scenario, int httpsPort, int dnsPort, string dnsUrl)
{
    string resolve = $"www.example.test:{httpsPort}:127.0.0.1";
    string byName = $"https://www.example.test:{httpsPort}/hello.txt";
    string resolver = $"127.0.0.1:{dnsPort}";
    return scenario switch
    {
        "without-dane" => ["-sS", "--cacert", "server.pem", "--resolve", resolve, byName],
        "insecure" => ["-sS", "-k", "--resolve", resolve, "--dane", resolver, byName],
        "no-resolver" => ["-sS", "--cacert", "server.pem", "--resolve", resolve, "--dane", $"127.0.0.1:{httpsPort}", byName],
        "by-address" => ["-sS", "--cacert", "server.pem", "--dane", $"127.0.0.1:{httpsPort}", $"https://127.0.0.1:{httpsPort}/hello.txt"],
        "record" or "tlsa-by-name" => ["-sS", $"{dnsUrl}_{httpsPort}._tcp.www.example.test?type=TYPE52"],
        _ => ["-sS", "--cacert", "server.pem", "--resolve", resolve, "--dane", resolver, byName],
    };
}

static string BoundUrlOf(CallToolResult started) =>
    started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

static string ContentOf(JsonElement curlRun, string stream) =>
    curlRun.GetProperty(stream).GetProperty("content").GetString()!;

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
