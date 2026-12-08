// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds one Redis key name into two databases through surl-mcp, reads each back with surl-mcp and curl-mcp,
// over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   apart      greeting in databases 1 and 2, read from both, and from database 0 (the default)
//   delete     DEL in one database leaves the other
//   list       list_keys and DBSIZE for each database
//   range      database 16
//   no-login   a client with no login
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "apart";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A Redis listener on a free port and one account, alice, whose password may cross it in clear.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "redis://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "alice:s3cret", "--allow-plaintext-auth" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string redisUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "range")
{
    await SetKeyAsync("greeting", "x", 16);
    await RunCurlAsync("-u", "alice:s3cret", redisUrl + "16/GET/greeting");
    return 0;
}

if (scenario == "no-login")
{
    await RunCurlAsync(redisUrl + "1/GET/greeting");
    return 0;
}

// The seed: the same key name in two databases, each with its own value, with no client and no login.
await SetKeyAsync("greeting", "from-app-one", 1);
await SetKeyAsync("greeting", "from-app-two", 2);

switch (scenario)
{
    case "delete":
        // DEL runs in database 1 only, and answers how many keys it removed.
        await RunCurlAsync("-u", "alice:s3cret", redisUrl + "1/DEL/greeting");
        await ReadKeyAsync("greeting", 1);
        await ReadKeyAsync("greeting", 2);
        break;
    case "list":
        await SetKeyAsync("other", "x", 1);
        int[] listedDatabases = [0, 1, 2];
        foreach (int database in listedDatabases)
        {
            await ListKeysAsync(database);
            await RunCurlAsync("-u", "alice:s3cret", redisUrl + $"{database}/DBSIZE");
        }

        break;
    default:
        int[] readDatabases = [1, 2, 0];
        foreach (int database in readDatabases)
        {
            await ReadKeyAsync("greeting", database);
            // The database number is the first segment of the URL path, then the command and its arguments.
            await RunCurlAsync("-u", "alice:s3cret", redisUrl + $"{database}/GET/greeting");
        }

        break;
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

// set_key takes the database, 0 to 15; a value outside that never reaches surl, and the host answers an invalid-params error.
async Task SetKeyAsync(string key, string value, int database)
{
    var arguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = key,
        ["value"] = value,
        ["database"] = database,
    };
    string label = $"set_key {key} in database {database}";
    try
    {
        CallToolResult result = await surl.CallToolAsync("set_key", arguments);
        if (result.IsError == true)
        {
            Console.WriteLine($"{label}: tool error: {TextOf(result)}");
            return;
        }

        JsonElement byteCount = result.StructuredContent!.Value.GetProperty("byte_count");
        Console.WriteLine($"{label}: {byteCount} bytes");
    }
    catch (McpProtocolException refused)
    {
        Console.WriteLine($"{label}: refused: {refused.Message}");
    }
}

// read_key answers the value of one database; a key missing there is a tool error, not an empty value.
async Task ReadKeyAsync(string key, int database)
{
    CallToolResult result = await surl.CallToolAsync("read_key", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = key,
        ["database"] = database,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"read_key database {database}: error: {TextOf(result)}");
        return;
    }

    JsonElement value = result.StructuredContent!.Value.GetProperty("text");
    Console.WriteLine($"read_key database {database}: {value}");
}

// list_keys answers the keys of one database, in order.
async Task ListKeysAsync(int database)
{
    CallToolResult result = await surl.CallToolAsync("list_keys", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["database"] = database,
    });
    IEnumerable<string> keys = result.StructuredContent!.Value
        .GetProperty("keys")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("key").GetString()!);
    Console.Write($"list_keys database {database}: [{string.Join(", ", keys)}]; ");
}

// The curl tool runs curl's own arguments, the URL path being the Redis command; -s keeps the progress meter out.
async Task RunCurlAsync(params string[] arguments)
{
    string[] curlArguments = ["-s", "-S", .. arguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    JsonElement curlRun = JsonDocument.Parse(TextOf(result)).RootElement;
    string output = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
    string error = curlRun.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();

    // The URL is the last argument; splitting off "redis:", "" and the authority leaves its path.
    string url = arguments[^1];
    string commandPath = url.Split('/', 4)[^1];
    string reply = output == "" ? "null" : output;
    string errorShown = error == "" ? "" : $" ({error})";
    Console.WriteLine($"curl {commandPath}: exit {curlRun.GetProperty("exitCode")}, {reply}{errorShown}");
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
