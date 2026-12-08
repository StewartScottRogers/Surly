// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds a surl-mcp server's memory from the fixtures folder, lets a test change a file
// over FTP through curl-mcp, reads the change over HTTP, and resets the server to the originals.
// Run: dotnet run seed-from-fixtures.cs [-- test|strict|no-uploads|on-disk]
//   test        seed, upload over FTP, read over HTTP, check the disk, reset (the default)
//   strict      the same server with --allow-anonymous and --allow-uploads left out
//   no-uploads  --allow-anonymous given, --allow-uploads left out
//   on-disk     serve the fixtures folder itself with --directory, then ask for a reset
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "test";
bool isServingTheFolderItself = scenario == "on-disk";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

Dictionary<string, string> fixtureFiles = ReadFixtureFiles();
string[] serverArguments = scenario switch
{
    "strict" => [],
    "no-uploads" => ["--allow-anonymous"],
    "on-disk" => ["--directory", "fixtures", "--allow-anonymous", "--allow-uploads"],
    _ => ["--allow-anonymous", "--allow-uploads"],
};
var startRequest = new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
};
if (!isServingTheFolderItself)
{
    startRequest["files"] = fixtureFiles;
}

CallToolResult started = await surl.CallToolAsync("start_server", startRequest);
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string ftpUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;
IEnumerable<string> seededNames = isServingTheFolderItself ? ["(the folder itself)"] : fixtureFiles.Keys;
Console.WriteLine($"seeded: {string.Join(", ", seededNames)}");

// The test: replace users.json over FTP with curl -T, then read it over HTTP.
await UploadNewUsersOverFtpAsync();
Console.WriteLine($"HTTP GET users.json: {await GetAsync("users.json")}");
Console.WriteLine($"fixtures/users.json on disk: {File.ReadAllText("fixtures/users.json").TrimEnd()}");

// The next test starts from the originals: reset_server returns the store to its state at start.
CallToolResult reset = await surl.CallToolAsync("reset_server", new Dictionary<string, object?> { ["server_id"] = serverId });
if (reset.IsError == true)
{
    Console.WriteLine($"reset_server refused: {Text(reset)}");
    return 1;
}

Console.WriteLine($"after reset, HTTP GET users.json: {await GetAsync("users.json")}");
return 0;

// Every file under fixtures/, by its '/' separated path, as text for start_server's files.
static Dictionary<string, string> ReadFixtureFiles()
{
    return Directory.EnumerateFiles("fixtures", "*", SearchOption.AllDirectories)
        .Order()
        .ToDictionary(
            fixturePath => Path.GetRelativePath("fixtures", fixturePath).Replace('\\', '/'),
            File.ReadAllText);
}

async Task UploadNewUsersOverFtpAsync()
{
    CallToolResult upload = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-T", "new-users.json", ftpUrl + "users.json" },
    });
    using JsonDocument answer = JsonDocument.Parse(Text(upload));
    Console.WriteLine($"FTP upload users.json: curl exit {answer.RootElement.GetProperty("exitCode")}");
}

// curl-mcp's transfer: one GET over HTTP, the body as text.
async Task<string> GetAsync(string path)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = httpUrl + path });
    using JsonDocument answer = JsonDocument.Parse(Text(fetched));
    return answer.RootElement.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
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

static string Text(CallToolResult result)
{
    return result.Content.OfType<TextContentBlock>().Single().Text;
}
