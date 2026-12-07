// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks a URL a user gave it with curl-mcp's parse_url against the server it started
// with surl-mcp, and fetches with transfer only when scheme, host and port all match.
// Run: dotnet run check-url.cs -- <url>
//   PORT in the URL is replaced by the port the server bound, as if the user had typed it.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

Uri boundUrl = await StartServerAsync(surl);
string givenUrl = args[0].Replace("PORT", boundUrl.Port.ToString());

// parse_url: DefaultPort fills in the scheme's port when the URL leaves it out.
CallToolResult parsed = await curl.CallToolAsync("parse_url", new Dictionary<string, object?>
{
    ["url"] = givenUrl,
    ["flags"] = new[] { "DefaultPort" },
});
string verdict = JudgeParsedUrl(parsed, boundUrl);
Console.WriteLine(verdict);

bool isForTheServer = verdict == "ok";
if (isForTheServer)
{
    // Only now is a request made.
    await FetchAndReportStatusAsync(curl, givenUrl);
}

await PrintExchangeCountAsync(surl);
return isForTheServer ? 0 : 1;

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

// surl-mcp: the server the user means, on a free port.
static async Task<Uri> StartServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    return new Uri(server.GetProperty("bound_urls")[0].GetString()!);
}

// Prints the parts parse_url found, then says whether they name the server, or why not.
static string JudgeParsedUrl(CallToolResult parsed, Uri boundUrl)
{
    JsonElement answer = ReadJsonAnswer(parsed);
    if (parsed.IsError == true)
    {
        return $"not a URL: {answer.GetProperty("failure").GetProperty("text")}";
    }

    JsonElement parts = answer.GetProperty("parts");
    string scheme = parts.GetProperty("scheme").GetString()!;
    string host = parts.GetProperty("host").GetString()!;
    string port = parts.GetProperty("port").GetString()!;
    string boundPort = boundUrl.Port.ToString();

    // The bound port changes between runs, so it is printed as PORT.
    string shownPort = port == boundPort ? "PORT" : port;
    Console.WriteLine($"scheme {scheme}, host {host}, port {shownPort}, path {parts.GetProperty("path")}");

    if (scheme != boundUrl.Scheme)
    {
        return $"wrong scheme: {scheme}, the server speaks {boundUrl.Scheme}";
    }

    if (host != boundUrl.Host)
    {
        return $"wrong host: {host}, the server is on {boundUrl.Host}";
    }

    if (port != boundPort)
    {
        return $"wrong port: {port}, the server is on PORT";
    }

    return "ok";
}

static async Task FetchAndReportStatusAsync(McpClient curl, string url)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    JsonElement answer = ReadJsonAnswer(fetched);
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
}

// What the server saw: list_servers counts the exchanges each server has had.
static async Task PrintExchangeCountAsync(McpClient surl)
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    JsonElement firstServer = listed.StructuredContent!.Value.GetProperty("servers")[0];
    Console.WriteLine($"exchanges on the server: {firstServer.GetProperty("exchange_count")}");
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
