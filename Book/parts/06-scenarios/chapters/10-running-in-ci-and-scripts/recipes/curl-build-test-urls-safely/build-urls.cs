// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent builds each test URL from test data with curl-mcp's build_url, checks it with parse_url
// before using it, and fetches with the curl tool from a surl-mcp server, over the official MCP SDK.
// Run: dotnet run build-urls.cs -- <case>
//   build     build, check and use an HTTP and an FTP URL, then read the logins surl judged (the default)
//   raw       build the same URL without UrlEncode, and check it
//   in-clear  use the built URLs on a server that keeps its default, refusing passwords in clear
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "build";

// The test data: a user name, a password and a path, each with characters a URL reserves.
const string User = "ann@example.com";
const string Password = "p@ss:w/rd 100%";
const string FilePath = "/q1 report#final.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

if (scenario == "raw")
{
    await BuildWithoutEncodingAndCheckAsync();
    return 1;
}

JsonElement server = await StartServerAsync(shouldAllowPasswordsInClear: scenario != "in-clear");

bool haveAllFetchesPassed = true;
foreach (JsonElement boundUrl in server.GetProperty("bound_urls").EnumerateArray())
{
    var listenUrl = new Uri(boundUrl.GetString()!);
    bool hasFetchPassed = await BuildCheckAndUseAsync(listenUrl);
    haveAllFetchesPassed &= hasFetchPassed;
}

await PrintTheLoginsSurlJudgedAsync(server.GetProperty("server_id").GetString()!);

return haveAllFetchesPassed ? 0 : 1;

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

// Without UrlEncode, build_url puts the parts in as they are, and parse_url cannot read the result back.
async Task BuildWithoutEncodingAndCheckAsync()
{
    JsonElement built = await CallCurlAsync("build_url", new()
    {
        ["scheme"] = "ftp",
        ["user"] = User,
        ["password"] = Password,
        ["host"] = "127.0.0.1",
        ["port"] = "21",
        ["path"] = FilePath,
    });
    Console.WriteLine($"built: {built.GetProperty("url")}");

    JsonElement check = await CallCurlAsync("parse_url", new() { ["url"] = built.GetProperty("url").GetString() });
    JsonElement failure = check.GetProperty("failure");
    Console.WriteLine($"check: {failure.GetProperty("kind")}: {failure.GetProperty("text")}");
    Console.WriteLine("not used");
}

// The server: the account and the file the test data names, over HTTP and FTP. Both send the password
// in clear, which surl refuses unchecked unless --allow-plaintext-auth is given.
async Task<JsonElement> StartServerAsync(bool shouldAllowPasswordsInClear)
{
    string[] login = ["--user", $"{User}:{Password}"];
    string[] serverArguments = shouldAllowPasswordsInClear ? ["--allow-plaintext-auth", .. login] : login;
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { [FilePath[1..]] = "q1 final\n" },
    });
    return started.StructuredContent!.Value;
}

// Build the URL for one listener, check it reads back as the test data, then fetch with it.
async Task<bool> BuildCheckAndUseAsync(Uri listenUrl)
{
    string url = await BuildEncodedUrlAsync(listenUrl);
    string urlWithoutPort = url.Replace($":{listenUrl.Port}/", ":<port>/");
    Console.WriteLine($"{listenUrl.Scheme} built: {urlWithoutPort}");

    bool arePartsTheTestData = await ReadsBackAsTheTestDataAsync(url, listenUrl.Host);
    Console.WriteLine($"{listenUrl.Scheme} parts read back: {arePartsTheTestData}");

    return await FetchAsync(url, listenUrl.Scheme);
}

// Build: each part as it is in the test data; UrlEncode percent-encodes what the URL reserves.
async Task<string> BuildEncodedUrlAsync(Uri listenUrl)
{
    JsonElement built = await CallCurlAsync("build_url", new()
    {
        ["scheme"] = listenUrl.Scheme,
        ["user"] = User,
        ["password"] = Password,
        ["host"] = listenUrl.Host,
        ["port"] = listenUrl.Port.ToString(),
        ["path"] = FilePath,
        ["flags"] = new[] { "UrlEncode" },
    });
    return built.GetProperty("url").GetString()!;
}

// Check: parse it back with UrlDecode; every part must be the test data again.
async Task<bool> ReadsBackAsTheTestDataAsync(string url, string expectedHost)
{
    JsonElement parsed = await CallCurlAsync("parse_url", new() { ["url"] = url, ["flags"] = new[] { "UrlDecode" } });
    JsonElement parts = parsed.GetProperty("parts");
    bool isUserSame = parts.GetProperty("user").GetString() == User;
    bool isPasswordSame = parts.GetProperty("password").GetString() == Password;
    bool isPathSame = parts.GetProperty("path").GetString() == FilePath;
    bool isHostSame = parts.GetProperty("host").GetString() == expectedHost;
    return isUserSame && isPasswordSame && isPathSame && isHostSame;
}

// Use: fetch the file with the curl tool.
async Task<bool> FetchAsync(string url, string scheme)
{
    JsonElement fetched = await CallCurlAsync("curl", new() { ["args"] = new[] { "-s", "-w", "%{response_code}", url } });
    string output = fetched.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r\n", "\n");
    string outputOnOneLine = output.Replace("\n", " ").Trim();
    int exitCode = fetched.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{scheme} exit {exitCode}: {outputOnOneLine}");
    return exitCode == 0;
}

// What surl recorded: the logins it judged, by account.
async Task PrintTheLoginsSurlJudgedAsync(string serverId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement events = recorded.StructuredContent!.Value;
    foreach (JsonElement login in events.GetProperty("events").EnumerateArray())
    {
        string judgement = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"recorded: {login.GetProperty("scheme")} {login.GetProperty("account")} {judgement}");
    }
}

// One curl-mcp call; curl-mcp answers in text, as JSON.
async Task<JsonElement> CallCurlAsync(string tool, Dictionary<string, object?> toolArguments)
{
    CallToolResult result = await curl.CallToolAsync(tool, toolArguments);
    return JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
}
