// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts one surl-mcp server that listens for FTP and HTTP, uploads a file over FTP with curl-mcp
// and fetches it over HTTP from the same server, over the official MCP SDK.
// Run: dotnet run share.cs [-- ftp-too|http-put|exchanges|uploads-off|no-login|put-uploads-off|put-no-login]
//   (no argument) fetch notes.txt over HTTP before and after the FTP upload, then read it from the store
//   ftp-too       after the upload, fetch the file over FTP as well
//   http-put      upload over HTTP, fetch over FTP
//   exchanges     what the server received on each of its two listeners
//   uploads-off   a server started without --allow-uploads
//   no-login      a server started without --allow-anonymous
//   put-uploads-off  upload over HTTP to a server started without --allow-uploads
//   put-no-login     upload over HTTP to a server started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "share";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

// The files to upload are local, and curl -T reads them from the folder curl-mcp is confined to.
File.WriteAllText("notes.txt", "uploaded over ftp\n");
File.WriteAllText("reply.txt", "uploaded over http\n");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

SharedServer server = await StartSharedServerAsync(surl, scenario);
Console.WriteLine($"schemes: {new Uri(server.FtpUrl).Scheme} {new Uri(server.HttpUrl).Scheme}");

switch (scenario)
{
    case "http-put":
        await PutOverHttpThenGetOverFtpAsync(curl, server);
        break;
    case "put-uploads-off" or "put-no-login":
        await PutOverHttpAsync(curl, server);
        break;
    case "uploads-off" or "no-login":
        await ShowCurlAsync(curl, "STOR over ftp", "-s", "-T", "notes.txt", server.FtpUrl + "notes.txt");
        break;
    default:
        await StoreOverFtpThenGetOverHttpAsync(surl, curl, server, scenario);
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

// surl-mcp: one server, two listen URLs, one store.
static async Task<SharedServer> StartSharedServerAsync(McpClient surl, string scenario)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "http://127.0.0.1:0" },
        ["arguments"] = SurlOptionsFor(scenario),
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    JsonElement boundUrls = answer.GetProperty("bound_urls");
    string ftpUrl = boundUrls[0].GetString()!;
    string httpUrl = boundUrls[1].GetString()!;
    return new SharedServer(serverId, ftpUrl, httpUrl);
}

// Each option that loosens something is surl's own, passed in surl's own words, and each refusal run leaves one out.
static List<string> SurlOptionsFor(string scenario)
{
    var surlOptions = new List<string>();
    bool shouldAllowAnonymous = scenario is not ("no-login" or "put-no-login");
    bool shouldAllowUploads = scenario is not ("uploads-off" or "put-uploads-off");
    if (shouldAllowAnonymous)
    {
        surlOptions.Add("--allow-anonymous");
    }

    if (shouldAllowUploads)
    {
        surlOptions.Add("--allow-uploads");
    }

    return surlOptions;
}

static async Task PutOverHttpAsync(McpClient curl, SharedServer server)
{
    string replyUrl = server.HttpUrl + "reply.txt";
    await ShowCurlAsync(curl, "PUT over http", "-s", "-T", "reply.txt", "-o", "reply.out", "-w", "%{http_code}", replyUrl);
}

static async Task PutOverHttpThenGetOverFtpAsync(McpClient curl, SharedServer server)
{
    await PutOverHttpAsync(curl, server);
    await ShowCurlAsync(curl, "GET over ftp", "-s", server.FtpUrl + "reply.txt");
}

static async Task StoreOverFtpThenGetOverHttpAsync(McpClient surl, McpClient curl, SharedServer server, string scenario)
{
    string httpNotesUrl = server.HttpUrl + "notes.txt";
    string ftpNotesUrl = server.FtpUrl + "notes.txt";
    await ShowCurlAsync(curl, "GET over http", "-s", "-o", "before.out", "-w", "%{http_code}", httpNotesUrl);
    await ShowCurlAsync(curl, "STOR then GET", "-T", "notes.txt", ftpNotesUrl, "--next", "-s", httpNotesUrl);
    if (scenario == "ftp-too")
    {
        await ShowCurlAsync(curl, "GET over ftp", "-s", ftpNotesUrl);
    }

    await ReadNotesFromTheStoreAsync(surl, server.ServerId);
    if (scenario == "exchanges")
    {
        await ShowWhatEachListenerReceivedAsync(surl, server.ServerId);
    }
}

static async Task ReadNotesFromTheStoreAsync(McpClient surl, string serverId)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/notes.txt",
    });
    string text = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    Console.Write($"read_file /notes.txt: {text}");
}

// The record can trail curl by a moment: ask again until each listener holds every line sent to it
// (one STOR; a GET before the upload and one after), for up to 10 s.
static async Task ShowWhatEachListenerReceivedAsync(McpClient surl, string serverId)
{
    (string Scheme, int SentCount)[] listeners = [("ftp", 1), ("http", 2)];
    foreach ((string scheme, int sentCount) in listeners)
    {
        List<string> lines = await WaitForReceivedLinesAsync(surl, serverId, scheme, sentCount);
        Console.WriteLine($"{scheme} received: {string.Join(", ", lines)}");
    }
}

static async Task<List<string>> WaitForReceivedLinesAsync(McpClient surl, string serverId, string scheme, int sentCount)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    List<string> lines = await ReceivedLinesAsync(surl, serverId, scheme);
    while (lines.Count < sentCount && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        lines = await ReceivedLinesAsync(surl, serverId, scheme);
    }

    return lines;
}

// One curl-mcp call: the exit code, whether the tool called it an error, and the output lines.
static async Task ShowCurlAsync(McpClient curl, string label, params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    string output = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    string[] lines = output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'))
        .ToArray();
    JsonElement exitCode = answer.RootElement.GetProperty("exitCode");
    string toolError = result.IsError == true ? "yes" : "no";
    string printedOutput = lines.Length > 0 ? ", " + string.Join(" ", lines) : "";
    Console.WriteLine($"{label}: exit {exitCode}, tool error: {toolError}{printedOutput}");
}

// surl-mcp get_exchanges, for one listener's scheme: the command or request line of each exchange that carried a file name.
static async Task<List<string>> ReceivedLinesAsync(McpClient surl, string serverId, string scheme)
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = scheme,
    });
    return result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"))
        .Where(line => line.StartsWith("STOR ") || line.StartsWith("GET /notes.txt"))
        .ToList();
}

record SharedServer(string ServerId, string FtpUrl, string HttpUrl);
