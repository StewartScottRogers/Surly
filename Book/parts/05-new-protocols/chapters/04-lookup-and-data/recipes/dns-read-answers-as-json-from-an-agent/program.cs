// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds a DNS zone into surl-mcp and reads MX, TXT and AAAA records as JSON through curl-mcp,
// over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   lookup            seed the zone, look up MX, TXT and AAAA (the default)
//   outside-the-zone  look up a name no zone holds
//   no-such-type      look up a type the name has no record of
//   no-zone           look up in a server that was given no zone
//   tcp               look up over TCP instead of UDP
//   read-zone         list the zones the server holds and read one back
//   second-zone       seed a second zone for the same apex
//   no-dns-listener   seed a zone into a server with only an HTTP listener
//   transfer          look up with curl-mcp's transfer tool, which has no JSON switch
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "lookup";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A DNS server on a free port; UDP and TCP share it. In no-dns-listener it is an HTTP server instead.
bool hasDnsListener = scenario != "no-dns-listener";
string listenUrl = hasDnsListener ? "dns://127.0.0.1:0" : "http://127.0.0.1:0";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { listenUrl },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string dnsUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

const string Zone = """
    $ORIGIN example.test.
    $TTL 300
    @    IN SOA  ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300
    @    IN NS   ns1.example.test.
    @    IN MX   10 mail.example.test.
    @    IN MX   20 mail2.example.test.
    @    IN TXT  "v=spf1 mx -all" "second string"
    @    IN AAAA 2001:db8::25
    mail IN A    192.0.2.25
    """;

// The exit code says whether the last tool call was an error, so every call below sets it.
CallToolResult lastResult = new();
bool shouldSeedZone = scenario != "no-zone";
if (shouldSeedZone)
{
    await SeedZoneAsync();
}

switch (scenario)
{
    case "lookup":
        await LookupAsync("example.test", "MX");
        await LookupAsync("example.test", "TXT");
        await LookupAsync("example.test", "AAAA");
        break;
    case "outside-the-zone":
        await LookupAsync("nope.invalid", "A");
        break;
    case "no-such-type":
        await LookupAsync("example.test", "SRV");
        break;
    case "no-zone":
        await LookupAsync("example.test", "MX");
        break;
    case "tcp":
        await LookupAsync("example.test", "AAAA", "--dns-transport", "tcp");
        break;
    case "read-zone":
        await ReadZonesAsync();
        break;
    case "second-zone":
        await SeedSecondZoneAsync();
        break;
    case "no-dns-listener":
        Console.WriteLine($"add_dns_zone: error: {TextOf(lastResult)}");
        break;
    case "transfer":
        await LookupWithTransferAsync();
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
}

bool wasToolError = lastResult.IsError == true;
Console.WriteLine($"tool error: {(wasToolError ? "yes" : "no")}");
return wasToolError ? 1 : 0;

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

// add_dns_zone adds a zone, from zone-file text, to the running server.
async Task<CallToolResult> AddZoneAsync()
{
    return await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["apex"] = "example.test",
        ["zone_text"] = Zone,
    });
}

async Task SeedZoneAsync()
{
    lastResult = await AddZoneAsync();
    if (lastResult.IsError == true)
    {
        return;
    }

    JsonElement apex = lastResult.StructuredContent!.Value.GetProperty("apex");
    Console.WriteLine($"add_dns_zone: {apex}");
}

async Task SeedSecondZoneAsync()
{
    lastResult = await AddZoneAsync();
    Console.WriteLine($"add_dns_zone again: error: {TextOf(lastResult)}");
}

// read_zone with no apex lists the zones; with one it answers the zone as master-file text.
async Task ReadZonesAsync()
{
    lastResult = await surl.CallToolAsync("read_zone", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    JsonElement firstZone = lastResult.StructuredContent!.Value.GetProperty("zones")[0];
    Console.WriteLine($"read_zone: {firstZone}");

    lastResult = await surl.CallToolAsync("read_zone", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["apex"] = "example.test",
    });
    string zoneText = lastResult.StructuredContent!.Value.GetProperty("zone").GetString()!;
    string thirdLine = zoneText.Split('\n')[2];
    Console.Write(thirdLine + "\n");

    lastResult = await surl.CallToolAsync("read_zone", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["apex"] = "nope.test",
    });
    Console.WriteLine($"read_zone nope.test: error: {TextOf(lastResult)}");
}

// The curl tool runs curl's own arguments: --dns-json asks for the answer as one line of JSON.
async Task LookupAsync(string name, string type, params string[] extraArguments)
{
    string[] curlArguments = ["-s", "--dns-json", .. extraArguments, $"{dnsUrl}{name}?type={type}"];
    lastResult = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });

    JsonElement curlRun = JsonDocument.Parse(TextOf(lastResult)).RootElement;
    string answerJson = curlRun
        .GetProperty("standardOutput")
        .GetProperty("content")
        .GetString()!;
    JsonElement answer = JsonDocument.Parse(answerJson).RootElement;
    JsonElement records = answer.GetProperty("answer");
    JsonElement exitCode = curlRun.GetProperty("exitCode");
    JsonElement status = answer.GetProperty("status");

    Console.WriteLine($"{type}: exit {exitCode}, {status}, {records.GetArrayLength()} records");
    foreach (JsonElement record in records.EnumerateArray())
    {
        Console.WriteLine($"  {record.GetProperty("data")}");
    }
}

// transfer takes a URL and no switches, so a dns URL comes back as dig-like text.
async Task LookupWithTransferAsync()
{
    lastResult = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = dnsUrl + "example.test?type=MX",
    });

    JsonElement transferred = JsonDocument.Parse(TextOf(lastResult)).RootElement;
    string body = transferred
        .GetProperty("body")
        .GetProperty("content")
        .GetString()!;
    string firstLine = body.Split('\n')[0];
    string bodyStart = firstLine.Split(',')[1].Trim();
    Console.WriteLine($"transfer: statusCode {transferred.GetProperty("statusCode")}, body starts {bodyStart}");
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
