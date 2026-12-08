// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent stands up a test environment with surl-mcp, HTTP, FTP, SMTP and IMAP on one server,
// and smoke-tests every listener with curl-mcp before the suite would run: one request each,
// failing fast. Over the official MCP SDK.
// Run: dotnet run smoke.cs [-- all|hung|gone]
//   all   every listener of the environment (the default)
//   hung  HTTP, then a listener that accepts but never answers, then IMAP
//   gone  a URL whose server has been stopped, then FTP
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "all";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The environment: four listeners on free ports over one store.
(string environmentId, string[] environmentUrls) = await StartAsync(
    ["http://127.0.0.1:0", "ftp://127.0.0.1:0", "smtp://127.0.0.1:0", "imap://127.0.0.1:0"],
    ["--mail-domain", "example.com", "--mailbox", "app@example.com:secret"]);
string httpUrl = environmentUrls[0];
string ftpUrl = environmentUrls[1];
string imapUrl = environmentUrls[3];

if (mode == "hung")
{
    string hungUrl = await StartHungListenerAsync();
    return await SmokeAsync(httpUrl, hungUrl, imapUrl);
}

if (mode == "gone")
{
    string goneUrl = await UrlOfAStoppedServerAsync();
    return await SmokeAsync(goneUrl, ftpUrl);
}

int smokeExitCode = await SmokeAsync(environmentUrls);
await PrintTheExchangesSurlStartedAsync();
return smokeExitCode;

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

// An SMTP listener that holds every connection for a minute before it says anything.
async Task<string> StartHungListenerAsync()
{
    (_, string[] hungUrls) = await StartAsync(["smtp://127.0.0.1:0"], ["--fault", "delay;ms=60000"]);
    return hungUrls[0];
}

// A server that was started and stopped: nothing listens at its URL any more.
async Task<string> UrlOfAStoppedServerAsync()
{
    (string stoppedId, string[] goneUrls) = await StartAsync(["http://127.0.0.1:0"], []);
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = stoppedId });
    return goneUrls[0];
}

// What the server saw: the scheme of each exchange it started.
async Task PrintTheExchangesSurlStartedAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = environmentId,
        ["kinds"] = new[] { "exchange_started" },
    });
    IEnumerable<string?> schemes = recorded.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(exchangeEvent => exchangeEvent.GetProperty("scheme").GetString());
    Console.WriteLine("exchanges: " + string.Join(", ", schemes));
}

// start_server on these listen URLs with these surl options; answers its ID and bound URLs.
async Task<(string ServerId, string[] BoundUrls)> StartAsync(string[] listenUrls, string[] surlOptions)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = listenUrls,
        ["arguments"] = surlOptions,
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string[] boundUrls = server
        .GetProperty("bound_urls")
        .EnumerateArray()
        .Select(boundUrl => boundUrl.GetString()!)
        .ToArray();
    return (serverId, boundUrls);
}

// One quick request to each URL in turn through the curl tool, in its own protocol: a GET over
// HTTP, a NOOP over the others. A listener passes if it answers at all, a refusal included. The
// first that does not answer within 3 seconds ends the check with curl's exit code.
async Task<int> SmokeAsync(params string[] targetUrls)
{
    foreach (string url in targetUrls)
    {
        string scheme = url[..url.IndexOf(':')];
        (int exitCode, string replyCode) = await AskOnceAsync(url, scheme);
        bool hasNotAnswered = exitCode != 0 && replyCode == "000";
        if (hasNotAnswered)
        {
            Console.WriteLine($"FAIL {url}: curl exit {exitCode}");
            return exitCode;
        }

        Console.WriteLine($"ok {scheme}: curl exit {exitCode}, reply {replyCode}");
    }

    return 0;
}

async Task<(int ExitCode, string ReplyCode)> AskOnceAsync(string url, string scheme)
{
    string[] request = scheme == "http" ? [] : ["-X", "NOOP"];
    string[] curlArguments = ["-s", "-m", "3", "-o", "smoke.out", "-w", "%{response_code}", .. request, url];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string replyCode = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return (exitCode, replyCode);
}
