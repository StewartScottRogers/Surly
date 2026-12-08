// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent transfers a whole DNS zone: surl-mcp starts the server and seeds the zone, curl-mcp asks for AXFR,
// over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   transfer                allow transfers, ask over TCP, list the records (the default)
//   refused-by-default      no --allow-zone-transfer, over TCP
//   refused-by-default-udp  no --allow-zone-transfer, over UDP
//   refused-over-udp        allow transfers, ask over UDP
//   not-an-apex             allow transfers, ask over TCP for a name inside the zone
//   text-answer             allow transfers, read the dig-like text and not the JSON
//   no-incremental-type     ask for IXFR
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool areTransfersAllowed = !scenario.StartsWith("refused-by-default");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A DNS server on a free port; UDP and TCP share it. --allow-zone-transfer goes in arguments, in surl's own words.
string[] serverArguments = areTransfersAllowed ? ["--allow-zone-transfer"] : [];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "dns://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string dnsUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["apex"] = "example.test",
    ["zone_text"] = """
        $ORIGIN example.test.
        $TTL 300
        @    IN SOA  ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300
        @    IN NS   ns1.example.test.
        @    IN MX   10 mail.example.test.
        mail IN A    192.0.2.25
        ns1  IN A    192.0.2.53
        """,
});

// The curl tool runs curl's own arguments: the type AXFR in the URL, the transport and the JSON switch before it.
string name = scenario == "not-an-apex" ? "mail.example.test" : "example.test";
string type = scenario == "no-incremental-type" ? "IXFR" : "AXFR";
bool shouldAskOverUdp = scenario is "refused-by-default-udp" or "refused-over-udp";
string transport = shouldAskOverUdp ? "udp" : "tcp";
bool wantsTextAnswer = scenario == "text-answer";

List<string> curlArguments = ["-s", "-S", "--dns-transport", transport];
if (!wantsTextAnswer)
{
    curlArguments.Add("--dns-json");
}

curlArguments.Add($"{dnsUrl}{name}?type={type}");
CallToolResult transfer = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = curlArguments.ToArray(),
});
JsonElement curlRun = JsonDocument.Parse(transfer.Content.OfType<TextContentBlock>().Single().Text).RootElement;
int exitCode = curlRun.GetProperty("exitCode").GetInt32();
string output = ContentOf(curlRun, "standardOutput");

if (exitCode != 0)
{
    // curl refused the type itself; its message is on standard error.
    string error = ContentOf(curlRun, "standardError").Trim();
    Console.WriteLine($"curl exit {exitCode}: {error}");
}
else if (wantsTextAnswer)
{
    PrintTextAnswer(output);
}
else
{
    PrintJsonAnswer(output, exitCode);
}

// The exit code says whether the curl call was a tool error.
bool wasToolError = transfer.IsError == true;
Console.WriteLine($"tool error: {(wasToolError ? "yes" : "no")}");
return wasToolError ? 1 : 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var hostTransport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(hostTransport);
}

static string ContentOf(JsonElement curlRun, string stream)
{
    return curlRun.GetProperty(stream).GetProperty("content").GetString()!;
}

// The text form: a header line that counts the answers, then a tab-separated line per record.
static void PrintTextAnswer(string output)
{
    string[] lines = output.Split('\n');
    string flagsLine = lines.Single(line => line.StartsWith(";; flags:"));
    Console.WriteLine(flagsLine);

    string[] records = lines
        .SkipWhile(line => line != ";; ANSWER SECTION:")
        .Skip(1)
        .TakeWhile(line => line != "")
        .ToArray();
    string firstType = records[0].Split('\t')[3];
    string lastType = records[^1].Split('\t')[3];
    Console.WriteLine($"first: {firstType}, last: {lastType}");
}

// The JSON form: curl-mcp's output is itself the JSON the server answered.
static void PrintJsonAnswer(string output, int exitCode)
{
    using JsonDocument answer = JsonDocument.Parse(output);
    JsonElement[] records = answer.RootElement.GetProperty("answer").EnumerateArray().ToArray();
    JsonElement status = answer.RootElement.GetProperty("status");
    Console.WriteLine($"{status}: {records.Length} records, curl exit {exitCode}");
    foreach (JsonElement record in records)
    {
        Console.WriteLine($"{record.GetProperty("name")} {record.GetProperty("type")}");
    }
}
