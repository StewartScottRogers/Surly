// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lets "the app" write keys into a surl Redis store, then lists what it left, reads each value and
// expiry, flags the keys with no expiry, and asks the server what it recorded, over the official MCP SDK.
// Run: dotnet run program.cs -- <case>
//   inspect         the app runs; list its keys, read them, flag those with no expiry (the default)
//   pages           list the app's keys two at a time
//   recorded        what the server recorded of the app's writes
//   wrong-password  the app runs with the wrong password and leaves nothing
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "inspect";
bool isWrongPassword = scenario == "wrong-password";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The store: a Redis listener on a free port and one account, app, whose password may cross it in clear.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "redis://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "app:pw", "--allow-plaintext-auth" },
});
JsonElement startAnswer = started.StructuredContent!.Value;
string serverId = startAnswer.GetProperty("server_id").GetString()!;
string redisUrl = startAnswer.GetProperty("bound_urls")[0].GetString()!;

string password = isWrongPassword ? "wrong" : "pw";
await RunTheAppAsync(password);

switch (scenario)
{
    case "pages":
        await PrintKeysPageByPageAsync();
        break;
    case "recorded":
        await PrintRecordedWritesAsync();
        break;
    case "wrong-password":
        await PrintWhatTheRefusedAppLeftAsync();
        break;
    default:
        await InspectKeysAsync();
        break;
}

return 0;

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

// The app: one curl run per write, as the account app. Two keys carry an hour's expiry (EX 3600), two forgot it,
// and one is not the app's namespace. With the wrong password the app writes nothing.
async Task RunTheAppAsync(string appPassword)
{
    string[] writes =
    [
        "SET/app:session:1/s1/EX/3600",
        "SET/app:session:2/s2/EX/3600",
        "SET/app:cache:home/page",
        "SET/app:config/v1",
        "SET/other:x/1",
    ];
    foreach (string write in writes)
    {
        CallToolResult run = await curl.CallToolAsync("curl", new Dictionary<string, object?>
        {
            ["args"] = new[] { "-s", "-S", "-u", $"app:{appPassword}", redisUrl + write },
        });
        if (isWrongPassword)
        {
            PrintRefusal(run);
            return;
        }
    }
}

// The first refused write is enough: its exit code and curl's error, cut after WRONGPASS.
static void PrintRefusal(CallToolResult run)
{
    JsonElement answer = ReadJsonAnswer(run);
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    int wrongPassAt = error.IndexOf("WRONGPASS", StringComparison.Ordinal);
    Console.WriteLine($"app: exit {answer.GetProperty("exitCode")}, {error[..wrongPassAt]}WRONGPASS");
}

// list_keys cuts a page at limit and says has_more; after_key starts the next page after the key given.
async Task PrintKeysPageByPageAsync()
{
    JsonElement firstPage = await ListKeysAsync(new() { ["pattern"] = "app:*", ["limit"] = 2 });
    string lastKey = firstPage
        .GetProperty("keys")
        .EnumerateArray()
        .Last()
        .GetProperty("key")
        .GetString()!;
    Console.WriteLine($"page 1: {KeyNames(firstPage)}, has_more {firstPage.GetProperty("has_more")}");

    JsonElement secondPage = await ListKeysAsync(new() { ["pattern"] = "app:*", ["limit"] = 2, ["after_key"] = lastKey });
    Console.WriteLine($"page 2: {KeyNames(secondPage)}, has_more {secondPage.GetProperty("has_more")}");
}

// get_events keeps what the server saw: each login it judged and each change to the keyspace.
async Task PrintRecordedWritesAsync()
{
    JsonElement changes = await GetEventsAsync(new() { ["kinds"] = new[] { "store_changed" }, ["store"] = "keyspace" });
    foreach (JsonElement change in changes.EnumerateArray())
    {
        Console.WriteLine($"{change.GetProperty("change")}: {change.GetProperty("name")}");
    }

    JsonElement logins = await GetEventsAsync(new() { ["kinds"] = new[] { "login_judged" }, ["account"] = "app" });
    int acceptedLogins = logins
        .EnumerateArray()
        .Count(login => login.GetProperty("is_accepted").GetBoolean());
    Console.WriteLine($"logins as app: {acceptedLogins} accepted");
}

// The refused logins are in the record, and the store holds nothing of the app's.
async Task PrintWhatTheRefusedAppLeftAsync()
{
    JsonElement logins = await GetEventsAsync(new() { ["kinds"] = new[] { "login_judged" } });
    JsonElement firstLogin = logins.EnumerateArray().First();
    Console.WriteLine($"login judged: account {firstLogin.GetProperty("account")}, accepted {firstLogin.GetProperty("is_accepted")}");

    JsonElement appKeys = await ListKeysAsync(new() { ["pattern"] = "app:*" });
    Console.WriteLine($"app's keys: [{KeyNames(appKeys)}]");

    CallToolResult missing = await ReadKeyAsync("app:config");
    bool isToolError = missing.IsError == true;
    string outcome = isToolError ? "error: " + missing.Content.OfType<TextContentBlock>().Single().Text : "found";
    Console.WriteLine($"read_key app:config: {outcome}");
}

// list_keys answers each key with its type and size, and expires_at only for a key that has one.
async Task InspectKeysAsync()
{
    JsonElement listed = await ListKeysAsync(new() { ["pattern"] = "app:*" });
    JsonElement keys = listed.GetProperty("keys");
    int keysWithoutExpiry = 0;
    foreach (JsonElement key in keys.EnumerateArray())
    {
        string keyName = key.GetProperty("key").GetString()!;
        CallToolResult read = await ReadKeyAsync(keyName);
        string value = read.StructuredContent!.Value.GetProperty("text").GetString()!;
        bool hasExpiry = key.TryGetProperty("expires_at", out JsonElement expiresAt);
        if (!hasExpiry)
        {
            keysWithoutExpiry++;
            Console.WriteLine($"{keyName} = {value}, NO EXPIRY");
            continue;
        }

        Console.WriteLine($"{keyName} = {value}, expires in about {MinutesUntil(expiresAt)} minutes");
    }

    Console.WriteLine($"{keys.GetArrayLength()} keys, {keysWithoutExpiry} without an expiry");
}

static double MinutesUntil(JsonElement expiresAt)
{
    DateTimeOffset expiry = DateTimeOffset.Parse(expiresAt.GetString()!);
    return Math.Round((expiry - DateTimeOffset.UtcNow).TotalMinutes);
}

async Task<JsonElement> ListKeysAsync(Dictionary<string, object?> listArguments)
{
    listArguments["server_id"] = serverId;
    CallToolResult listed = await surl.CallToolAsync("list_keys", listArguments);
    return listed.StructuredContent!.Value;
}

async Task<CallToolResult> ReadKeyAsync(string keyName)
{
    return await surl.CallToolAsync("read_key", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = keyName,
    });
}

async Task<JsonElement> GetEventsAsync(Dictionary<string, object?> filter)
{
    filter["server_id"] = serverId;
    CallToolResult got = await surl.CallToolAsync("get_events", filter);
    return got.StructuredContent!.Value.GetProperty("events");
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument document = JsonDocument.Parse(answerText);
    return document.RootElement.Clone();
}

static string KeyNames(JsonElement page)
{
    IEnumerable<string?> names = page
        .GetProperty("keys")
        .EnumerateArray()
        .Select(key => key.GetProperty("key").GetString());
    return string.Join(", ", names);
}
