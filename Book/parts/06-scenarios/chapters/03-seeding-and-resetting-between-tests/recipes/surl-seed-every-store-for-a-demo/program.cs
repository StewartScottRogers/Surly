// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fills every store of one surl-mcp server for a demo: a web page, a mail, a retained MQTT
// message, a Redis key, directory entries and a DNS zone, then reads each back.
// Run: dotnet run program.cs -- <case>
//   seed       seed all six stores and read each back with surl-mcp (the default)
//   clients    seed, then fetch the page, the zone and the mail with curl-mcp, as the demo's clients would
//   no-login   seed, then ask Redis, LDAP and MQTT with no login
//   refused    two seeds the server refuses, and what they left behind
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string People = "dn: dc=example,dc=com\nobjectClass: domain\ndc: example\n\n"
    + "dn: uid=ann,dc=example,dc=com\nobjectClass: inetOrgPerson\nuid: ann\ncn: Ann Lee\nsn: Lee\nmail: ann@example.com\n";
const string Zone = "$ORIGIN shop.test.\n$TTL 300\n@ IN SOA ns1 admin 1 3600 600 86400 300\n@ IN NS ns1\nns1 IN A 127.0.0.1\nwww IN A 127.0.0.1\n";

string scenario = args.Length > 0 ? args[0] : "seed";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, seven listeners on free ports, one mailbox.
CallToolResult startResult = await SurlAsync("start_server", new()
{
    ["listen_urls"] = new[]
    {
        "http://127.0.0.1:0",
        "smtp://127.0.0.1:0",
        "imap://127.0.0.1:0",
        "mqtt://127.0.0.1:0",
        "redis://127.0.0.1:0",
        "ldap://127.0.0.1:0",
        "dns://127.0.0.1:0",
    },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "ann@example.com:s3cret" },
});
JsonElement started = startResult.StructuredContent!.Value;
string serverId = started.GetProperty("server_id").GetString()!;
string[] boundUrls = [.. started.GetProperty("bound_urls").EnumerateArray().Select(url => url.GetString()!)];
string httpUrl = boundUrls[0];
string imapUrl = boundUrls[2];
string mqttUrl = boundUrls[3];
string redisUrl = boundUrls[4];
string ldapUrl = boundUrls[5];
string dnsUrl = boundUrls[6];

if (scenario == "refused")
{
    await TryTwoSeedsTheServerRefusesAsync();
    return 0;
}

await SeedEveryStoreAsync();

switch (scenario)
{
    case "clients":
        await FetchAsTheDemosClientsAsync();
        break;
    case "no-login":
        await AskWithNoLoginAsync();
        break;
    default:
        await ReadEveryStoreBackAsync();
        break;
}

return 0;

// A mail for an address with no mailbox, and a batch of two entries whose second has no parent.
async Task TryTwoSeedsTheServerRefusesAsync()
{
    CallToolResult mail = await SurlAsync("seed_mail", new()
    {
        ["server_id"] = serverId,
        ["to"] = "bob@example.com",
        ["message"] = "Subject: hi\r\n\r\nhello\r\n",
    });
    Console.WriteLine($"seed_mail bob: tool error {Yes(mail)}, {Text(mail)}");

    await SurlAsync("add_ldap_entries", new() { ["server_id"] = serverId, ["ldif"] = People });
    CallToolResult batch = await SurlAsync("add_ldap_entries", new()
    {
        ["server_id"] = serverId,
        ["ldif"] = "dn: uid=cy,dc=example,dc=com\nobjectClass: inetOrgPerson\nuid: cy\ncn: Cy\nsn: Cy\n\n"
            + "dn: uid=dee,ou=gone,dc=example,dc=com\nobjectClass: inetOrgPerson\nuid: dee\ncn: Dee\nsn: Dee\n",
    });
    Console.WriteLine($"add_ldap_entries cy, dee: tool error {Yes(batch)}, {Text(batch)}");

    string ldif = await ReadDirectoryAsync();
    string holdsCyAnswer = ldif.Contains("uid=cy,") ? "yes" : "no";
    Console.WriteLine($"directory holds uid=cy: {holdsCyAnswer}");
}

// The seeds, one tool per store. None needs a login or a client.
async Task SeedEveryStoreAsync()
{
    CallToolResult page = await SurlAsync("put_file", new()
    {
        ["server_id"] = serverId,
        ["path"] = "/index.html",
        ["text"] = "<h1>Demo shop</h1>\n",
    });
    Console.WriteLine($"put_file: {Text(page)}");

    CallToolResult mail = await SurlAsync("seed_mail", new()
    {
        ["server_id"] = serverId,
        ["to"] = "ann@example.com",
        ["message"] = "From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Your order 42\r\n\r\nShipped today.\r\n",
    });
    Console.WriteLine($"seed_mail: {Text(mail)}");

    CallToolResult status = await SurlAsync("publish_message", new()
    {
        ["server_id"] = serverId,
        ["topic"] = "shop/status",
        ["payload"] = "open",
        ["retain"] = true,
    });
    Console.WriteLine($"publish_message: {Text(status)}");

    CallToolResult cart = await SurlAsync("set_key", new() { ["server_id"] = serverId, ["key"] = "cart:ann", ["value"] = "2 items" });
    Console.WriteLine($"set_key: {Text(cart)}");

    CallToolResult people = await SurlAsync("add_ldap_entries", new() { ["server_id"] = serverId, ["ldif"] = People });
    Console.WriteLine($"add_ldap_entries: {Text(people)}");

    CallToolResult zone = await SurlAsync("add_dns_zone", new() { ["server_id"] = serverId, ["apex"] = "shop.test", ["zone_text"] = Zone });
    Console.WriteLine($"add_dns_zone: {Text(zone)}");
}

// What the demo's clients see over the wire: the page, a name in the zone, the mail.
async Task FetchAsTheDemosClientsAsync()
{
    string page = StandardOutput(await CurlAsync("-s", httpUrl + "index.html"));
    Console.WriteLine($"http: {page}");

    string zoneAnswer = StandardOutput(await CurlAsync("-s", dnsUrl + "www.shop.test"));
    string wwwRecord = zoneAnswer.Split('\n').First(line => line.StartsWith("www.shop.test."));
    Console.WriteLine($"dns: {wwwRecord}");

    string subject = StandardOutput(await CurlAsync("-s", "-u", "ann@example.com:s3cret", imapUrl + "INBOX;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)"));
    Console.WriteLine($"imap: {subject}");
}

// The other three need an account: the server is surly to a client that brings none.
async Task AskWithNoLoginAsync()
{
    Console.WriteLine($"redis: exitCode {ExitCode(await CurlAsync("-s", redisUrl + "GET/cart:ann"))}");
    Console.WriteLine($"ldap: exitCode {ExitCode(await CurlAsync("-s", "-u", ":", ldapUrl + "dc=example,dc=com??sub?(uid=ann)"))}");
    Console.WriteLine($"mqtt: exitCode {ExitCode(await CurlAsync("-s", "--max-time", "5", mqttUrl + "shop/status"))}");
}

// Read each store back without a client.
async Task ReadEveryStoreBackAsync()
{
    JsonElement file = await SurlAnswerAsync("read_file", new() { ["server_id"] = serverId, ["path"] = "/index.html" });
    Console.WriteLine($"read_file: {file.GetProperty("content_type")} {file.GetProperty("text").GetString()!.TrimEnd()}");

    JsonElement inbox = await SurlAnswerAsync("list_messages", new()
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
    });
    IEnumerable<string> messageSummaries = inbox
        .GetProperty("messages")
        .EnumerateArray()
        .Select(message => $"uid {message.GetProperty("uid")}, {message.GetProperty("size")} bytes");
    Console.WriteLine($"list_messages: {string.Join(", ", messageSummaries)}");

    JsonElement retained = await SurlAnswerAsync("read_retained_message", new() { ["server_id"] = serverId, ["topic"] = "shop/status" });
    Console.WriteLine($"read_retained_message: {retained.GetProperty("topic")} {retained.GetProperty("text")}");

    JsonElement key = await SurlAnswerAsync("read_key", new() { ["server_id"] = serverId, ["key"] = "cart:ann" });
    Console.WriteLine($"read_key: {key.GetProperty("key")} {key.GetProperty("type")} {key.GetProperty("text")}");

    string ldif = await ReadDirectoryAsync();
    IEnumerable<string> distinguishedNames = ldif
        .Split('\n')
        .Where(line => line.StartsWith("dn: "))
        .Select(line => line[4..]);
    Console.WriteLine($"read_directory: {string.Join(", ", distinguishedNames)}");

    JsonElement zoneAnswer = await SurlAnswerAsync("read_zone", new() { ["server_id"] = serverId, ["apex"] = "shop.test" });
    string zoneText = zoneAnswer.GetProperty("zone").GetString()!;
    Console.WriteLine($"read_zone: {zoneText.Split('\n').First(line => line.StartsWith("www."))}");
}

async Task<string> ReadDirectoryAsync()
{
    JsonElement directory = await SurlAnswerAsync("read_directory", new() { ["server_id"] = serverId });
    return directory.GetProperty("ldif").GetString()!;
}

Task<CallToolResult> SurlAsync(string tool, Dictionary<string, object?> arguments)
{
    return surl.CallToolAsync(tool, arguments).AsTask();
}

async Task<JsonElement> SurlAnswerAsync(string tool, Dictionary<string, object?> arguments)
{
    CallToolResult result = await SurlAsync(tool, arguments);
    return result.StructuredContent!.Value;
}

string Text(CallToolResult result)
{
    return result.Content.OfType<TextContentBlock>().Single().Text;
}

string Yes(CallToolResult result)
{
    return result.IsError == true ? "yes" : "no";
}

// curl-mcp answers in text, as JSON: exitCode and the standard output.
async Task<JsonElement> CurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    return JsonDocument.Parse(Text(result)).RootElement;
}

string StandardOutput(JsonElement answer)
{
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return output.Replace("\r", "").Trim().Replace("\t", " ");
}

string ExitCode(JsonElement answer)
{
    return answer.GetProperty("exitCode").GetRawText();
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
