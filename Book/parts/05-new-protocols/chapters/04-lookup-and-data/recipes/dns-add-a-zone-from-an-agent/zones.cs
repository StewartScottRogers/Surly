// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent adds a DNS zone to a running surl through surl-mcp, reads it back with read_zone, and
// looks a name up with curl through curl-mcp. Run: dotnet run zones.cs -- <case>
//   solution            add_dns_zone, read_zone, then curl looks up www.example.com
//   zone-as-served      read_zone with an apex: the zone's records, names in full
//   refused-until-added curl looks up www.example.com before and after add_dns_zone
//   no-such-name        curl looks up a name the zone does not hold
//   second-zone         add_dns_zone again for the same apex
//   no-soa              add_dns_zone with a zone that has no SOA record
//   no-such-zone        read_zone for an apex nobody added
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A DNS server on a free port, holding no zone yet.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "dns://127.0.0.1:0" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string dnsUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// A master file; names without a final dot are relative to the apex.
const string Zone =
    "$TTL 3600\n" +
    "@    IN SOA ns1 admin 1 7200 3600 1209600 300\n" +
    "@    IN NS  ns1\n" +
    "ns1  IN A   127.0.0.1\n" +
    "www  IN A   192.0.2.10\n";

switch (scenario)
{
    case "solution":
        await AddZoneAsync("example.com", Zone);
        await ReadZoneAsync(null);
        await LookupAsync("www.example.com");
        break;
    case "zone-as-served":
        await AddZoneAsync("example.com", Zone);
        await ReadZoneAsync("example.com");
        break;
    case "refused-until-added":
        await LookupAsync("www.example.com");
        await AddZoneAsync("example.com", Zone);
        await LookupAsync("www.example.com");
        break;
    case "no-such-name":
        await AddZoneAsync("example.com", Zone);
        await LookupAsync("nope.example.com");
        break;
    case "second-zone":
        string zoneWithNewAddress = Zone.Replace("192.0.2.10", "192.0.2.99");
        await AddZoneAsync("example.com", Zone);
        await AddZoneAsync("example.com", zoneWithNewAddress);
        await LookupAsync("www.example.com");
        break;
    case "no-soa":
        await AddZoneAsync("example.org", "$TTL 3600\nwww IN A 192.0.2.1\n");
        await ReadZoneAsync(null);
        break;
    case "no-such-zone":
        await AddZoneAsync("example.com", Zone);
        await ReadZoneAsync("example.net");
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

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

// add_dns_zone parses the zone and serves it at once, as if it had been a file at start.
async Task AddZoneAsync(string apex, string zoneText)
{
    CallToolResult result = await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["apex"] = apex,
        ["zone_text"] = zoneText,
    });

    if (result.IsError == true)
    {
        Console.WriteLine($"add_dns_zone {apex}: error: {TextOf(result)}");
        return;
    }

    JsonElement byteCount = result.StructuredContent!.Value.GetProperty("byte_count");
    Console.WriteLine($"add_dns_zone {apex}: {byteCount} bytes");
}

// read_zone with no apex lists the apexes served; with one, it answers that zone's records.
async Task ReadZoneAsync(string? apex)
{
    var arguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    if (apex is not null)
    {
        arguments["apex"] = apex;
    }

    CallToolResult result = await surl.CallToolAsync("read_zone", arguments);
    if (result.IsError == true)
    {
        Console.WriteLine($"read_zone {apex}: error: {TextOf(result)}");
        return;
    }

    JsonElement answer = result.StructuredContent!.Value;
    if (apex is null)
    {
        Console.WriteLine($"read_zone: {answer.GetProperty("zones").GetRawText()}");
        return;
    }

    Console.Write($"read_zone {apex}:\n{answer.GetProperty("zone").GetString()}");
}

// The curl tool asks over the dns: URL; the program prints the status and the answer's records.
async Task LookupAsync(string name)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", dnsUrl + name },
    });
    using JsonDocument answer = JsonDocument.Parse(TextOf(result));
    JsonElement exitCode = answer.RootElement.GetProperty("exitCode");
    string output = answer.RootElement
        .GetProperty("standardOutput")
        .GetProperty("content")
        .GetString()!;

    string status = Regex.Match(output, @"status: (\w+)").Groups[1].Value;
    Console.WriteLine($"curl exit {exitCode}, {name}: {status}");

    foreach (string record in AnswerRecordsOf(output))
    {
        Console.WriteLine("  " + record);
    }
}

// The answer section runs from its header to the first blank line or the end of the output.
static string[] AnswerRecordsOf(string output)
{
    Match answerSection = Regex.Match(output, @";; ANSWER SECTION:\n(.*?)\n(?:\n|\z)", RegexOptions.Singleline);
    return answerSection.Groups[1].Value.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
